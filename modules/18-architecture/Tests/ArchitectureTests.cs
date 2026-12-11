using Microsoft.Extensions.DependencyInjection;

namespace M18.Architecture.Tests;

public class WorkItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 4, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Ex1_Requires_a_title_and_trims_it()
    {
        Assert.Throws<DomainException>(() => new WorkItem(Guid.NewGuid(), "  "));
        Assert.Equal("Ship v2", new WorkItem(Guid.NewGuid(), "  Ship v2 ").Title);
    }

    [Fact]
    public void Ex1_Assigning_records_an_event_once()
    {
        var item = new WorkItem(Guid.NewGuid(), "Ship v2");

        item.AssignTo("ada");
        item.AssignTo("ada");     // no change, no event
        item.AssignTo("linus");

        Assert.Equal("linus", item.Assignee);
        Assert.Equal([new WorkItemAssigned(item.Id, "ada"), new WorkItemAssigned(item.Id, "linus")], item.Events);
        Assert.Throws<DomainException>(() => item.AssignTo(" "));
    }

    [Fact]
    public void Ex1_Completing_needs_an_assignee_and_happens_once()
    {
        var item = new WorkItem(Guid.NewGuid(), "Ship v2");
        Assert.Throws<DomainException>(() => item.Complete(Now));

        item.AssignTo("ada");
        item.Complete(Now);

        Assert.True(item.IsCompleted);
        Assert.Equal(Now, item.CompletedAt);
        Assert.Equal(new WorkItemCompleted(item.Id, Now), item.Events[^1]);
        Assert.Throws<DomainException>(() => item.Complete(Now));
        Assert.Throws<DomainException>(() => item.AssignTo("linus"));
        Assert.Equal(2, item.Events.Count);   // failed operations record nothing
    }

    [Fact]
    public void Ex1_Events_can_be_cleared_after_dispatch()
    {
        var item = new WorkItem(Guid.NewGuid(), "Ship v2");
        item.AssignTo("ada");

        item.ClearEvents();

        Assert.Empty(item.Events);
    }
}

public class DispatcherTests
{
    public sealed record Ping(string Message) : IRequest<string>;
    public sealed record Unhandled : IRequest<int>;
    public sealed record Add(int A, int B) : IRequest<int>;

    private sealed class PingHandler(List<string> log) : IRequestHandler<Ping, string>
    {
        public Task<string> Handle(Ping request, CancellationToken ct)
        {
            log.Add("handler");
            return Task.FromResult($"pong:{request.Message}");
        }
    }

    private sealed class AddHandler : IRequestHandler<Add, int>
    {
        public Task<int> Handle(Add request, CancellationToken ct) => Task.FromResult(request.A + request.B);
    }

    private sealed class Tracing<TRequest, TResponse>(List<string> log, string name) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public async Task<TResponse> Handle(TRequest request, Func<Task<TResponse>> next, CancellationToken ct)
        {
            log.Add($"{name} before");
            var response = await next();
            log.Add($"{name} after");
            return response;
        }
    }

    private static ServiceProvider Build(List<string> log, Action<IServiceCollection>? more = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(log);
        services.AddScoped<Dispatcher>();
        services.AddScoped<IRequestHandler<Ping, string>, PingHandler>();
        services.AddScoped<IRequestHandler<Add, int>, AddHandler>();
        more?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    [Fact]
    public async Task Ex2_Routes_each_request_to_its_handler()
    {
        using var provider = Build([]);
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();

        Assert.Equal("pong:hi", await dispatcher.Send(new Ping("hi")));
        Assert.Equal(5, await dispatcher.Send(new Add(2, 3)));
    }

    [Fact]
    public async Task Ex2_Works_when_the_caller_only_knows_the_interface()
    {
        using var provider = Build([]);
        using var scope = provider.CreateScope();
        IRequest<string> request = new Ping("typed as the interface");

        Assert.Equal("pong:typed as the interface", await scope.ServiceProvider.GetRequiredService<Dispatcher>().Send(request));
    }

    [Fact]
    public async Task Ex2_A_missing_handler_is_an_error()
    {
        using var provider = Build([]);
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher.Send(new Unhandled()));
    }

    [Fact]
    public async Task Ex2_Behaviors_wrap_the_handler_in_registration_order()
    {
        var log = new List<string>();
        using var provider = Build(log, services =>
        {
            services.AddScoped<IPipelineBehavior<Ping, string>>(sp => new Tracing<Ping, string>(sp.GetRequiredService<List<string>>(), "outer"));
            services.AddScoped<IPipelineBehavior<Ping, string>>(sp => new Tracing<Ping, string>(sp.GetRequiredService<List<string>>(), "inner"));
        });
        using var scope = provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<Dispatcher>().Send(new Ping("x"));

        Assert.Equal(["outer before", "inner before", "handler", "inner after", "outer after"], log);
    }
}

public class ValidationBehaviorTests
{
    private sealed record Cmd(string Value) : IRequest<string>;

    private sealed class Rule(string? error) : IValidator<Cmd>
    {
        public IEnumerable<string> Validate(Cmd instance) => error is null ? [] : [error];
    }

    [Fact]
    public async Task Ex3_Valid_requests_reach_the_handler()
    {
        var behavior = new ValidationBehavior<Cmd, string>([new Rule(null), new Rule(null)]);

        Assert.Equal("handled", await behavior.Handle(new Cmd("x"), () => Task.FromResult("handled"), CancellationToken.None));
    }

    [Fact]
    public async Task Ex3_Invalid_requests_are_stopped_with_every_error()
    {
        var behavior = new ValidationBehavior<Cmd, string>([new Rule("first"), new Rule(null), new Rule("second")]);
        var handlerCalled = false;

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            behavior.Handle(new Cmd("x"), () => { handlerCalled = true; return Task.FromResult("handled"); }, CancellationToken.None));

        Assert.Equal(["first", "second"], ex.Errors);
        Assert.False(handlerCalled);
    }
}

public class CreateWorkItemSliceTests
{
    [Theory]
    [InlineData("", "Title is required.")]
    [InlineData("   ", "Title is required.")]
    public void Ex4_Validator_requires_a_title(string title, string error) =>
        Assert.Equal([error], new CreateWorkItem.Validator().Validate(new CreateWorkItem.Command(title)));

    [Fact]
    public void Ex4_Validator_limits_the_length()
    {
        var validator = new CreateWorkItem.Validator();

        Assert.Equal(["Title is too long."], validator.Validate(new CreateWorkItem.Command(new string('x', 101))));
        Assert.Empty(validator.Validate(new CreateWorkItem.Command(new string('x', 100))));
    }

    [Fact]
    public async Task Ex4_Handler_creates_assigns_and_stores()
    {
        var repository = new InMemoryWorkItemRepository();

        var id = await new CreateWorkItem.Handler(repository).Handle(new CreateWorkItem.Command("Write docs", "ada"), CancellationToken.None);

        var stored = repository.Find(id);
        Assert.NotNull(stored);
        Assert.Equal(("Write docs", "ada"), (stored.Title, stored.Assignee));
        Assert.Equal([new WorkItemAssigned(id, "ada")], stored.Events);
    }

    [Fact]
    public async Task Ex5_The_whole_slice_through_the_container()
    {
        using var provider = new ServiceCollection().AddWorkItems()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        var repository = provider.GetRequiredService<IWorkItemRepository>();

        var id = await dispatcher.Send(new CreateWorkItem.Command("Plan sprint"));
        var rejected = await Assert.ThrowsAsync<ValidationException>(() => dispatcher.Send(new CreateWorkItem.Command("  ")));

        Assert.Equal("Plan sprint", repository.Find(id)?.Title);
        Assert.Equal(["Title is required."], rejected.Errors);
        Assert.Single(repository.All);   // the invalid command never reached the handler
    }
}
