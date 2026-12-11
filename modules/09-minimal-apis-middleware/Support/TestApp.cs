using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace M09.MinimalApis.Support;

/// <summary>
/// Boots a real ASP.NET Core pipeline on an in-memory server. This is what Program.cs does,
/// minus Kestrel. Module 11 shows WebApplicationFactory, which does the same for a whole app.
/// </summary>
public sealed class TestApp : IAsyncDisposable
{
    private readonly WebApplication _app;

    private TestApp(WebApplication app) => (_app, Client) = (app, app.GetTestClient());

    public HttpClient Client { get; }
    public IServiceProvider Services => _app.Services;

    public static async Task<TestApp> StartAsync(
        Action<WebApplication> pipeline,
        Action<IServiceCollection>? services = null,
        Dictionary<string, string?>? configuration = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Test" });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(configuration ?? []);
        services?.Invoke(builder.Services);

        var app = builder.Build();
        pipeline(app);
        await app.StartAsync();
        return new TestApp(app);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
