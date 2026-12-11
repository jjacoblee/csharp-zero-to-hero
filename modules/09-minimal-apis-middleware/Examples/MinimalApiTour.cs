using System.Net;
using System.Net.Http.Json;
using M09.MinimalApis.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace M09.MinimalApis.Examples;

public class MinimalApiTour
{
    public record Greeting(string Message, int Times);
    public record NewUser(string Name, int Age);

    private sealed class Counter { public int Value; }

    [Fact]
    public async Task Parameters_bind_by_convention()
    {
        await using var app = await TestApp.StartAsync(app =>
        {
            // Express: app.get('/hello/:name', (req, res) => ...req.params, req.query, req.headers...
            // Here the lambda's PARAMETERS declare what you need and the framework binds them:
            app.MapGet("/hello/{name}", (
                string name,                                    // route value (matches {name})
                int? times,                                     // query string ?times=3 (nullable = optional)
                [FromHeader(Name = "X-Lang")] string? lang,     // header
                Counter counter,                                // a registered service, injected
                HttpContext http,                               // escape hatch to everything
                CancellationToken ct) =>                        // fires if the client disconnects
            {
                counter.Value++;
                var word = lang == "fr" ? "Bonjour" : "Hello";
                return new Greeting($"{word} {name}", times ?? 1);   // returned objects become JSON
            });

            app.MapPost("/users", (NewUser user) => Results.Ok(user.Name.ToUpperInvariant())); // body from JSON
        }, services => services.AddSingleton<Counter>());

        var request = new HttpRequestMessage(HttpMethod.Get, "/hello/ada?times=3") { Headers = { { "X-Lang", "fr" } } };
        var greeting = await (await app.Client.SendAsync(request)).Content.ReadFromJsonAsync<Greeting>();
        var created = await app.Client.PostAsJsonAsync("/users", new NewUser("ada", 36));
        var badType = await app.Client.GetAsync("/hello/ada?times=lots");

        Assert.Equal(new Greeting("Bonjour ada", 3), greeting);
        Assert.Equal("\"ADA\"", await created.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, badType.StatusCode);   // binding failure = automatic 400
        Assert.Equal(1, app.Services.GetRequiredService<Counter>().Value);
    }

    [Fact]
    public async Task TypedResults_put_every_possible_response_in_the_signature()
    {
        await using var app = await TestApp.StartAsync(app =>
        {
            app.MapGet("/items/{id:int}", Results<Ok<string>, NotFound> (int id) =>
                id == 1 ? TypedResults.Ok("found") : TypedResults.NotFound());
        });

        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/items/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync("/items/2")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync("/items/abc")).StatusCode); // :int constraint: no route
    }

    [Fact]
    public async Task Middleware_wraps_everything_after_it_in_registration_order()
    {
        var log = new List<string>();

        await using var app = await TestApp.StartAsync(app =>
        {
            // app.use((req, res, next) => { ...; next(); ... }) with one difference: you AWAIT next(),
            // so the code after it runs on the way back out, with the response in hand.
            app.Use(async (context, next) => { log.Add("A in"); await next(context); log.Add("A out"); });
            app.Use(async (context, next) => { log.Add("B in"); await next(context); log.Add("B out"); });
            app.MapGet("/", () => { log.Add("endpoint"); return "ok"; });
        });

        await app.Client.GetAsync("/");

        Assert.Equal(["A in", "B in", "endpoint", "B out", "A out"], log);
    }

    [Fact]
    public async Task Middleware_can_short_circuit()
    {
        await using var app = await TestApp.StartAsync(app =>
        {
            app.Use(async (context, next) =>
            {
                if (context.Request.Path.StartsWithSegments("/blocked"))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;   // never calls next
                    return;
                }
                await next(context);
            });
            app.MapGet("/blocked/thing", () => "never reached");
            app.MapGet("/open", () => "fine");
        });

        Assert.Equal(HttpStatusCode.Forbidden, (await app.Client.GetAsync("/blocked/thing")).StatusCode);
        Assert.Equal("fine", await app.Client.GetStringAsync("/open"));
    }

    [Fact]
    public async Task Route_groups_share_a_prefix_and_filters()
    {
        await using var app = await TestApp.StartAsync(app =>
        {
            var v1 = app.MapGroup("/api/v1")
                .AddEndpointFilter(async (context, next) =>
                {
                    // An endpoint filter runs AFTER routing and binding, around ONE endpoint (or group).
                    // It can see the bound arguments, which middleware cannot.
                    var result = await next(context);
                    context.HttpContext.Response.Headers["X-Api-Version"] = "1";
                    return result;
                });

            v1.MapGet("/ping", () => "pong");
            app.MapGet("/ping", () => "root pong");
        });

        var grouped = await app.Client.GetAsync("/api/v1/ping");
        var root = await app.Client.GetAsync("/ping");

        Assert.Equal("1", grouped.Headers.GetValues("X-Api-Version").Single());
        Assert.False(root.Headers.Contains("X-Api-Version"));
    }

    [Fact]
    public async Task Unhandled_exceptions_become_problem_details()
    {
        await using var app = await TestApp.StartAsync(app =>
        {
            app.UseExceptionHandler();   // first in the pipeline so it catches everything after it
            app.MapGet("/boom", string () => throw new InvalidOperationException("secret internal detail"));
        }, services => services.AddProblemDetails());

        var response = await app.Client.GetAsync("/boom");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(500, problem!.Status);
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync()); // RFC 9457 shape, no leak
    }
}
