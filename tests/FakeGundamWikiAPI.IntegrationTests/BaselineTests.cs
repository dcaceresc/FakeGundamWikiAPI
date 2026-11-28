using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

// Startup uses static SiteConfig; never run application instances concurrently.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace FakeGundamWikiAPI.IntegrationTests;

public sealed class BaselineTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "gundam-baseline-" + Guid.NewGuid());
    private WebApplicationFactory<Universe> app = null!;
    private HttpClient client = null!;
    private readonly string username = "baseline-" + Guid.NewGuid().ToString("N");
    private string[]? expectedUniverseNames;
    private const string Password = "Synthetic-test-password-123!";

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(directory);
        var database = Path.Combine(directory, "baseline.db");
        // Optional recovery probe always copies the input, never opens it for writes.
        var recovery = Environment.GetEnvironmentVariable("BASELINE_RECOVERY_DB");
        if (!string.IsNullOrEmpty(recovery))
        {
            File.Copy(recovery, database);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(database, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            using var source = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={database};Mode=ReadOnly");
            source.Open();
            using var command = source.CreateCommand();
            command.CommandText = "SELECT UniverseName FROM Universes ORDER BY UniverseName";
            using var reader = command.ExecuteReader();
            expectedUniverseNames = [];
            while (reader.Read()) expectedUniverseNames = [.. expectedUniverseNames, reader.GetString(0)];
        }
        app = new WebApplicationFactory<Universe>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services => services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(directory, "keys"))));
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:FakeGundamWikiAPI"] = $"Data Source={database};Pooling=False",
                ["Jwt:Key"] = "Synthetic-baseline-signing-key-not-a-production-secret-123456789",
                ["Jwt:Issuer"] = "baseline-tests",
                ["Jwt:Audience"] = "baseline-tests",
                ["Jwt:ExpirationTime"] = "15"
            }));
        });
        client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // Fixture provisioning only: all behavior assertions go through HTTP.
        var authentication = scope.ServiceProvider.GetRequiredService<AuthenticationService>();
        var user = User.Create(username, "Baseline", "Test", authentication.HashPassword(Password));
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var role = await db.Roles.SingleAsync(r => r.RoleName == "Administrator");
        db.UserRoles.Add(user.AssignRole(role.RoleId));
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        client?.Dispose();
        if (app is not null) await app.DisposeAsync();
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    private async Task<JsonElement> Login()
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { "accessToken", "refreshTokenValue" }, Keys(json));
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("accessToken").GetString()));
        Assert.Matches("^[a-f0-9]{32}$", json.GetProperty("refreshTokenValue").GetString()!);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", json.GetProperty("accessToken").GetString());
        return json;
    }

    private static string[] Keys(JsonElement json) => json.EnumerateObject().Select(p => p.Name).Order().ToArray();

    [Fact]
    public async Task QueriesRequireJwtAndMissingObjectsReturn404()
    {
        var response = await client.GetAsync("/api/universes");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
        await Login();
        response = await client.GetAsync("/api/universes");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var universes = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, universes.ValueKind);
        response = await client.GetAsync("/api/universes/2147483647");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RestoredCopyServesItsOwnRows()
    {
        await Login();
        var names = (await client.GetFromJsonAsync<JsonElement[]>("/api/universes"))!
            .Select(x => x.GetProperty("universeName").GetString()!)
            .OrderBy(x => x, StringComparer.Ordinal).ToArray();
        // Same binary ordering as the SQLite probe, so non-ASCII names cannot diverge.
        Assert.Equal(expectedUniverseNames ?? [], names);
    }

    [Fact]
    public async Task UniverseCrudPreservesJsonAuditAndToggleSemantics()
    {
        await Login();
        var name = "Baseline-" + Guid.NewGuid();
        var response = await client.PostAsJsonAsync("/api/universes", new { universeName = name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("universeId").GetInt32();
        Assert.Equal($"api/universes/{id}", response.Headers.Location!.OriginalString);
        Assert.Contains("series", Keys(created));
        Assert.Equal(username, created.GetProperty("createdBy").GetString());
        Assert.True(DateTime.TryParse(created.GetProperty("created").GetString(), out _));
        var get = await client.GetAsync($"/api/universes/{id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var original = await get.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { "created", "createdBy", "isActive", "lastModified", "lastModifiedBy", "universeId", "universeName" }, Keys(original));
        Assert.Equal(name, original.GetProperty("universeName").GetString());
        Assert.True(original.GetProperty("isActive").GetBoolean());
        var before = await client.GetStringAsync("/api/universes");
        response = await client.PutAsJsonAsync($"/api/universes/{id}", new { universeId = id + 1, universeName = "Rejected" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("\"The universe id in the request does not match the id in the route\"", await response.Content.ReadAsStringAsync());
        Assert.Equal(original.ToString(), (await client.GetFromJsonAsync<JsonElement>($"/api/universes/{id}")).ToString());
        Assert.Equal(before, await client.GetStringAsync("/api/universes"));
        response = await client.PutAsJsonAsync($"/api/universes/{id}", new { universeId = id, universeName = name + "-updated" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(name + "-updated", updated.GetProperty("universeName").GetString());
        Assert.Equal(username, updated.GetProperty("lastModifiedBy").GetString());
        Assert.True(DateTime.TryParse(updated.GetProperty("lastModified").GetString(), out _));
        foreach (var active in new[] { false, true })
        {
            response = await client.DeleteAsync($"/api/universes/{id}");
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal("", await response.Content.ReadAsStringAsync());
            var entity = await client.GetFromJsonAsync<JsonElement>($"/api/universes/{id}");
            Assert.Equal(active, entity.GetProperty("isActive").GetBoolean());
            var list = await client.GetFromJsonAsync<JsonElement[]>("/api/universes");
            Assert.Contains(list!, x => x.GetProperty("universeId").GetInt32() == id && x.GetProperty("isActive").GetBoolean() == active);
        }
    }

    [Fact]
    public async Task LoginFailuresHaveDistinctStatuses()
    {
        foreach (var (user, password, status) in new[]
        {
            ("missing-" + username, Password, HttpStatusCode.NotFound),
            (username, "incorrect", HttpStatusCode.Unauthorized)
        })
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new { username = user, password });
            Assert.Equal(status, response.StatusCode);
            Assert.Equal("", await response.Content.ReadAsStringAsync());
        }
        await Login();
    }

    [Fact]
    public async Task RefreshRotatesAndReplayRevokesEveryTokenOfTheUser()
    {
        var login = await Login();
        var token = login.GetProperty("refreshTokenValue").GetString();
        // A second, independent login chain: replay must revoke this one too.
        var other = (await client.PostAsJsonAsync("/api/auth/login", new { username, password = Password }))
            .Content.ReadFromJsonAsync<JsonElement>().Result.GetProperty("refreshTokenValue").GetString()!;
        var response = await client.PostAsJsonAsync("/api/auth/refreshToken", new { refreshToken = token });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rotated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { "accessToken", "refreshToken" }, Keys(rotated));
        Assert.NotEqual(token, rotated.GetProperty("refreshToken").GetString());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", rotated.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/universes")).StatusCode);
        response = await client.PostAsJsonAsync("/api/auth/refreshToken", new { refreshToken = token });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
        response = await client.PostAsJsonAsync("/api/auth/refreshToken", new { refreshToken = rotated.GetProperty("refreshToken").GetString() });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
        response = await client.PostAsJsonAsync("/api/auth/refreshToken", new { refreshToken = other });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnknownRefreshReturns400()
    {
        var response = await client.PostAsJsonAsync("/api/auth/refreshToken", new { refreshToken = "unknown" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AdminLoginRequiresAntiforgeryAndIssuesCookie()
    {
        var response = await client.GetAsync("/Maintainer/Configurations");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("https://localhost/Admin?ReturnUrl=%2FMaintainer%2FConfigurations", response.Headers.Location!.OriginalString);
        response = await client.PostAsync("/Security/Account", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = username, ["Password"] = Password
        }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        response = await client.GetAsync("/admin");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, "The real login form must provide an antiforgery token.");
        response = await client.PostAsync("/Security/Account", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = username, ["Password"] = Password,
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value)
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Maintainer/Configurations", response.Headers.Location!.OriginalString);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(".AspNetCore.Cookies="));
        response = await client.GetAsync("/Maintainer/Configurations");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/universes")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Security/Account/Logout")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Maintainer/Configurations")).StatusCode);
    }

    [Fact]
    public async Task UsersPayloadKeepsTheBaselinePasswordKeyWithoutExposingHashes()
    {
        await Login();
        var response = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var users = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, users.ValueKind);
        Assert.NotEqual(0, users.GetArrayLength());
        // The baseline contract always serialized `password` as null; the entity stores only
        // HashPassword, so the key stays for compatibility and must never carry a hash.
        var userKeys = new[] { "created", "createdBy", "firstName", "isActive", "lastModified", "lastModifiedBy", "lastName", "password", "roles", "userId", "userName" };
        var roleKeys = new[] { "created", "createdBy", "isActive", "lastModified", "lastModifiedBy", "roleId", "roleName" };
        foreach (var user in users.EnumerateArray())
        {
            Assert.Equal(userKeys, Keys(user));
            Assert.Equal(JsonValueKind.Null, user.GetProperty("password").ValueKind);
            Assert.False(user.TryGetProperty("hashPassword", out _));
            var roles = user.GetProperty("roles");
            Assert.Equal(JsonValueKind.Array, roles.ValueKind);
            foreach (var role in roles.EnumerateArray())
                Assert.Equal(roleKeys, Keys(role));
        }
    }

    [Fact]
    public async Task DocumentationPageRendersWhenTheExampleTableIsEmpty()
    {
        // A brand-new database seeds no examples, which is exactly what a Free Render instance
        // does on every cold start, so the documentation pages must still render.
        foreach (var route in new[] { "/Docs", "/Docs/Universes", "/Docs/Users" })
        {
            var response = await client.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        }
    }

    [Fact]
    public async Task OpenApiDocumentRequiresBearerAndKeepsItsApiPaths()
    {
        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>();
        var paths = document.GetProperty("paths");
        foreach (var path in new[] { "/api/auth/login", "/api/auth/refreshToken", "/api/universes", "/api/universes/{id}" })
            Assert.True(paths.TryGetProperty(path, out _), path);
        var bearer = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("Bearer", bearer.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearer.GetProperty("bearerFormat").GetString());
        var requirement = Assert.Single(document.GetProperty("security").EnumerateArray());
        Assert.True(requirement.TryGetProperty("Bearer", out var scopes),
            "The global security requirement must reference the Bearer scheme, as on .NET 8.");
        Assert.Equal(JsonValueKind.Array, scopes.ValueKind);
        Assert.Equal(0, scopes.GetArrayLength());
    }

    [Fact]
    public async Task ScalarUiServesHtml()
    {
        var response = await client.GetAsync("/scalar/v1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<div id=\"app\">", html);
    }
}
