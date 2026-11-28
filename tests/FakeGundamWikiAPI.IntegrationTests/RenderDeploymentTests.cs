using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FakeGundamWikiAPI.Data.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FakeGundamWikiAPI.IntegrationTests;

// Covers the Render hosting contract: an unauthenticated health probe and forwarded proxy headers.
public sealed class RenderDeploymentTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "gundam-render-" + Guid.NewGuid());
    private WebApplicationFactory<Universe> app = null!;
    private HttpClient proxied = null!;
    private HttpClient terminated = null!;

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(directory);
        var database = Path.Combine(directory, "render.db");
        app = new WebApplicationFactory<Universe>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:FakeGundamWikiAPI"] = $"Data Source={database};Pooling=False",
                ["Jwt:Key"] = "Synthetic-render-signing-key-not-a-production-secret-123456789",
                ["Jwt:Issuer"] = "render-tests",
                ["Jwt:Audience"] = "render-tests",
                ["Jwt:ExpirationTime"] = "15"
            }));
            // Render terminates TLS at its proxy, so the container has no HTTPS endpoint of its own.
            // An explicit port keeps UseHttpsRedirection active and makes the assertion meaningful.
            builder.ConfigureServices(services =>
                services.Configure<HttpsRedirectionOptions>(options => options.HttpsPort = 443));
        });
        // Render forwards plain HTTP to the container and describes the original scheme in a header.
        proxied = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"), AllowAutoRedirect = false
        });
        // Existing clients reach the app through an in-memory host that already reports TLS.
        terminated = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        await Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        proxied?.Dispose();
        terminated?.Dispose();
        var disposal = app is null ? Task.CompletedTask : app.DisposeAsync().AsTask();
        return disposal.ContinueWith(_ =>
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }, TaskScheduler.Default);
    }

    [Fact]
    public async Task HealthEndpointAnswers200WithoutAuthentication()
    {
        var response = await terminated.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { "status" }, body.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal("ok", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task ForwardedProtoFromTheProxyIsHonoredInsteadOfRedirected()
    {
        // Control: without the proxy header the redirect middleware is active, so this request
        // proves the forwarded-header assertion below cannot pass on its own.
        var control = await proxied.GetAsync("/health");
        Assert.Equal(HttpStatusCode.TemporaryRedirect, control.StatusCode);
        Assert.Equal("https://localhost/health", control.Headers.Location!.OriginalString);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "203.0.113.7");
        var forwarded = await proxied.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, forwarded.StatusCode);
        var body = await forwarded.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", body.GetProperty("status").GetString());
    }
}
