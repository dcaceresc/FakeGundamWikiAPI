using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using FakeGundamWikiAPI.Data;
using FakeGundamWikiAPI.Data.Entities;
using FakeGundamWikiAPI.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FakeGundamWikiAPI.IntegrationTests;

// Covers the start-up seed against a database that already holds the configured administrator:
// a missing Administrator assignment must be restored, exactly once, without rewriting the
// account, and further restarts must not add a second assignment.
// Every assertion goes through HTTP, except reading how many assignments the database holds.
public sealed class AdministratorRoleSeedTests
{
    private const string DemoUserName = "admin";
    private const string DemoPassword = "admin123";
    private const string OperatorPassword = "Synthetic-operator-password-123!";

    [Fact]
    public async Task ExistingAdministratorWithoutTheRoleGetsItOnTheNextStart()
    {
        using var database = new RepeatedStarts("Development");

        // The first start seeds the documented administrator together with its assignment.
        database.Start();
        Assert.Equal(1, await database.CountAdministratorAssignmentsAsync());

        // A later run left the account in place but lost the assignment, and the account had
        // its password changed: an existing account is never rewritten by the seed.
        await database.ChangeAdministratorAsync(OperatorPassword, keepRole: false);
        Assert.Equal(0, await database.CountAdministratorAssignmentsAsync());
        database.Stop();

        database.Start();

        Assert.Equal(1, await database.CountAdministratorAssignmentsAsync());

        var accessToken = await database.LoginAsync(DemoUserName, OperatorPassword);
        Assert.Contains("Administrator", DecodeTokenPayload(accessToken));

        var form = await database.PostLoginFormAsync(DemoUserName, OperatorPassword);
        Assert.Equal(HttpStatusCode.Redirect, form.StatusCode);
        Assert.Equal("/Maintainer/Configurations", form.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task RestartingTwiceKeepsASingleAdministratorAssignment()
    {
        using var database = new RepeatedStarts("Development");

        database.Start();
        database.Stop();
        database.Start();
        database.Stop();
        database.Start();

        Assert.Equal(1, await database.CountAdministratorAssignmentsAsync());
        await database.LoginAsync(DemoUserName, DemoPassword);
    }

    private static string DecodeTokenPayload(string token)
    {
        var payload = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        return Encoding.UTF8.GetString(Convert.FromBase64String(payload));
    }

    // One database, started as many times as the scenario needs: stopping disposes the host, so
    // the next start runs the real start-up path again over the rows the previous one left.
    private sealed class RepeatedStarts : IDisposable
    {
        private readonly string directory;
        private readonly Dictionary<string, string?> settings;
        private WebApplicationFactory<Universe>? app;
        private HttpClient? client;

        public RepeatedStarts(string environment)
        {
            directory = Path.Combine(Path.GetTempPath(), "gundam-role-seed-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:FakeGundamWikiAPI"] =
                    $"Data Source={Path.Combine(directory, "seed.db")};Pooling=False",
                ["Jwt:Key"] = "Synthetic-role-seed-signing-key-not-a-production-secret-123456789",
                ["Jwt:Issuer"] = "role-seed-tests",
                ["Jwt:Audience"] = "role-seed-tests",
                ["Jwt:ExpirationTime"] = "15"
            };
            EnvironmentName = environment;
        }

        private string EnvironmentName { get; }

        public void Start()
        {
            if (app is not null)
                throw new InvalidOperationException("The host is already running.");

            app = new WebApplicationFactory<Universe>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment(EnvironmentName);
                builder.ConfigureServices(services => services.AddDataProtection()
                    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(directory, "keys"))));
                builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
            });
            client = app.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
            });
        }

        public void Stop()
        {
            client?.Dispose();
            client = null;
            app?.Dispose();
            app = null;
        }

        public async Task<int> CountAdministratorAssignmentsAsync()
        {
            using var scope = Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await context.UserRoles.CountAsync(x => x.Role.RoleName == "Administrator");
        }

        public async Task ChangeAdministratorAsync(string password, bool keepRole)
        {
            using var scope = Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var authentication = scope.ServiceProvider.GetRequiredService<AuthenticationService>();

            var user = await context.Users.SingleAsync(x => x.UserName == DemoUserName);
            // The entity has no password-specific setter: Update replaces the stored hash only.
            user.Update(user.UserName, user.FirstName, user.LastName, authentication.HashPassword(password));

            if (!keepRole)
            {
                var assignments = await context.UserRoles
                    .Where(x => x.UserId == user.UserId && x.Role.RoleName == "Administrator")
                    .ToListAsync();
                context.UserRoles.RemoveRange(assignments);
            }

            await context.SaveChangesAsync();
        }

        public async Task<string> LoginAsync(string userName, string password)
        {
            if (client is null)
                throw new InvalidOperationException("The host is not running.");

            var response = await client.PostAsJsonAsync("/api/auth/login", new { username = userName, password });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
            var token = json.GetProperty("accessToken").GetString();
            Assert.False(string.IsNullOrWhiteSpace(token));
            return token!;
        }

        public async Task<HttpResponseMessage> PostLoginFormAsync(string userName, string password)
        {
            if (client is null)
                throw new InvalidOperationException("The host is not running.");

            var page = await client.GetAsync("/admin");
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            var token = Regex.Match(await page.Content.ReadAsStringAsync(),
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
            Assert.True(token.Success, "The login form must provide an antiforgery token.");
            return await client.PostAsync("/Security/Account", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Username"] = userName,
                ["Password"] = password,
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value)
            }));
        }

        private IServiceProvider Services =>
            app?.Services ?? throw new InvalidOperationException("The host is not running.");

        public void Dispose()
        {
            Stop();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
