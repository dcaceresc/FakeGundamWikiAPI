using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FakeGundamWikiAPI.Data.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FakeGundamWikiAPI.IntegrationTests;

// Covers the start-up seed of a brand-new database: what it stores and who can sign in afterwards.
// Every assertion goes through HTTP, so it describes what a deployment really answers.
public sealed class SeedTests
{
    private const string DemoUserName = "admin";
    private const string DemoPassword = "admin123";
    private const string WrongPassword = "not-the-seeded-password";
    private const string ConfiguredUserName = "deployment-admin";
    private const string ConfiguredPassword = "Synthetic-configured-seed-password-123!";

    [Fact]
    public async Task DevelopmentSeedsAWorkingAdministrator()
    {
        using var database = new FreshDatabase("Development");

        // A plaintext stored password aborts VerifyPassword, so a clean 401 is itself evidence
        // that the seeded value is a real PBKDF2 hash and not the raw password.
        var rejected = await database.Client.PostAsJsonAsync("/api/auth/login",
            new { username = DemoUserName, password = WrongPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        Assert.Equal("", await rejected.Content.ReadAsStringAsync());

        var accessToken = await database.LoginAsync(DemoUserName, DemoPassword);
        Assert.Contains("Administrator", DecodeTokenPayload(accessToken));

        var form = await database.PostLoginFormAsync(DemoUserName, DemoPassword);
        Assert.Equal(HttpStatusCode.Redirect, form.StatusCode);
        Assert.Equal("/Maintainer/Configurations", form.Headers.Location!.OriginalString);
        Assert.Contains(form.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith(".AspNetCore.Cookies="));

        // The administrator role reaches an Administrator-only page, and the configuration
        // seed other code reads is still created.
        var page = await database.Client.GetAsync("/Maintainer/Configurations");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("SiteStatus", html);
        Assert.Contains("SiteURL", html);
    }

    [Fact]
    public async Task ProductionSeedsNoAdministratorWithoutConfiguration()
    {
        using var database = new FreshDatabase("Production");

        var response = await database.Client.PostAsJsonAsync("/api/auth/login",
            new { username = DemoUserName, password = DemoPassword });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());

        var form = await database.PostLoginFormAsync(DemoUserName, DemoPassword);
        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
        Assert.DoesNotContain(form.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            cookie => cookie.StartsWith(".AspNetCore.Cookies="));
        Assert.Contains("Invalid username", await form.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ProductionSeedsTheConfiguredAdministrator()
    {
        using var database = new FreshDatabase("Production",
            ("Seed:AdminUserName", ConfiguredUserName),
            ("Seed:AdminPassword", ConfiguredPassword));

        var accessToken = await database.LoginAsync(ConfiguredUserName, ConfiguredPassword);
        Assert.Contains("Administrator", DecodeTokenPayload(accessToken));

        var form = await database.PostLoginFormAsync(ConfiguredUserName, ConfiguredPassword);
        Assert.Equal(HttpStatusCode.Redirect, form.StatusCode);
        Assert.Equal("/Maintainer/Configurations", form.Headers.Location!.OriginalString);

        // Configuring the deployment administrator must not revive the documented demo account.
        var demo = await database.Client.PostAsJsonAsync("/api/auth/login",
            new { username = DemoUserName, password = DemoPassword });
        Assert.Equal(HttpStatusCode.NotFound, demo.StatusCode);
        Assert.Equal("", await demo.Content.ReadAsStringAsync());
    }

    private static string DecodeTokenPayload(string token)
    {
        var payload = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        return Encoding.UTF8.GetString(Convert.FromBase64String(payload));
    }

    // A factory per scenario: every test starts from a database that does not exist yet.
    private sealed class FreshDatabase : IDisposable
    {
        private readonly string directory;
        private readonly WebApplicationFactory<Universe> app;

        public HttpClient Client { get; }

        public FreshDatabase(string environment, params (string Key, string Value)[] seedConfiguration)
        {
            directory = Path.Combine(Path.GetTempPath(), "gundam-seed-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:FakeGundamWikiAPI"] =
                    $"Data Source={Path.Combine(directory, "seed.db")};Pooling=False",
                ["Jwt:Key"] = "Synthetic-seed-signing-key-not-a-production-secret-123456789",
                ["Jwt:Issuer"] = "seed-tests",
                ["Jwt:Audience"] = "seed-tests",
                ["Jwt:ExpirationTime"] = "15"
            };
            foreach (var (key, value) in seedConfiguration) settings[key] = value;

            app = new WebApplicationFactory<Universe>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment(environment);
                builder.ConfigureServices(services => services.AddDataProtection()
                    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(directory, "keys"))));
                builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
            });
            Client = app.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
            });
        }

        public async Task<string> LoginAsync(string userName, string password)
        {
            var response = await Client.PostAsJsonAsync("/api/auth/login", new { username = userName, password });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(new[] { "accessToken", "refreshTokenValue" },
                json.EnumerateObject().Select(p => p.Name).Order().ToArray());
            var token = json.GetProperty("accessToken").GetString();
            Assert.False(string.IsNullOrWhiteSpace(token));
            return token!;
        }

        public async Task<HttpResponseMessage> PostLoginFormAsync(string userName, string password)
        {
            var page = await Client.GetAsync("/admin");
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            var token = Regex.Match(await page.Content.ReadAsStringAsync(),
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
            Assert.True(token.Success, "The login form must provide an antiforgery token.");
            return await Client.PostAsync("/Security/Account", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Username"] = userName,
                ["Password"] = password,
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value)
            }));
        }

        public void Dispose()
        {
            Client.Dispose();
            app.Dispose();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
