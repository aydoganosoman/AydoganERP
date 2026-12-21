using BuildingBlocks.Application.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace AydoganERP.Tests;

public class SenderTests
{
    [Fact]
    public async Task Send_RunsBehavioursInRegistrationOrder_AroundHandler()
    {
        var log = new List<string>();

        var result = await CreateSender(log, typeof(FirstBehaviour<,>), typeof(SecondBehaviour<,>)).Send(new Ping("x"));

        Assert.Equal("pong:x", result);
        Assert.Equal(new[] { "first:in", "second:in", "handler", "second:out", "first:out" }, log);
    }

    [Fact]
    public async Task Send_SkipsBehaviourWhoseConstraintDoesNotMatch()
    {
        var log = new List<string>();

        await CreateSender(log, typeof(FirstBehaviour<,>), typeof(MarkedOnlyBehaviour<,>)).Send(new Ping("x"));
        Assert.DoesNotContain("marked", log);

        await CreateSender(log, typeof(FirstBehaviour<,>), typeof(MarkedOnlyBehaviour<,>)).Send(new MarkedPing());
        Assert.Contains("marked", log);
    }

    [Fact]
    public async Task Send_PropagatesOriginalException()
    {
        var sender = CreateSender(new List<string>(), typeof(FirstBehaviour<,>));

        await Assert.ThrowsAsync<ArithmeticException>(() => sender.Send(new Failing()));
    }

    [Fact]
    public async Task Behaviour_CanShortCircuitHandler()
    {
        var log = new List<string>();

        var result = await CreateSender(log, typeof(ShortCircuitBehaviour<,>)).Send(new Ping("x"));

        Assert.Null(result);
        Assert.DoesNotContain("handler", log);
    }

    [Fact]
    public async Task Send_ForwardsCancellationToken()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => CreateSender(new List<string>()).Send(new Cancellable(), cancellation.Token));
    }

    [Fact]
    public async Task Send_WithoutHandler_Throws()
    {
        var sender = CreateSender(new List<string>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.Send(new Unhandled()));
    }

    [Fact]
    public async Task Send_DispatchesCommandAndQueryHandlers()
    {
        var log = new List<string>();
        var sender = CreateSender(log);

        var cmdResult = await sender.Send(new SampleCommand("abc"));
        var queryResult = await sender.Send(new SampleQuery(42));

        Assert.Equal("cmd:abc", cmdResult);
        Assert.Equal(84, queryResult);
    }

    private static ISender CreateSender(List<string> log, params Type[] behaviours)
    {
        var services = new ServiceCollection();
        services.AddSingleton(log);
        services.AddRequestPipeline(behaviours);
        services.AddRequestHandlers(typeof(SenderTests).Assembly);
        return services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<ISender>();
    }

    public record Ping(string Value) : IRequest<string>;
    public record SampleCommand(string Value) : ICommand<string>;
    public record SampleQuery(int Number) : IQuery<int>;
    public interface IMarked;

    public class SampleCommandHandler : ICommandHandler<SampleCommand, string>
    {
        public Task<string> Handle(SampleCommand request, CancellationToken cancellationToken) =>
            Task.FromResult("cmd:" + request.Value);
    }

    public class SampleQueryHandler : IQueryHandler<SampleQuery, int>
    {
        public Task<int> Handle(SampleQuery request, CancellationToken cancellationToken) =>
            Task.FromResult(request.Number * 2);
    }
    public record MarkedPing : IRequest<string>, IMarked;
    public record Failing : IRequest<string>;
    public record Cancellable : IRequest<string>;
    public record Unhandled : IRequest<string>;

    public class PingHandler(List<string> log) : IRequestHandler<Ping, string>
    {
        public Task<string> Handle(Ping request, CancellationToken cancellationToken)
        {
            log.Add("handler");
            return Task.FromResult("pong:" + request.Value);
        }
    }

    public class MarkedHandler : IRequestHandler<MarkedPing, string>
    {
        public Task<string> Handle(MarkedPing request, CancellationToken cancellationToken) => Task.FromResult("ok");
    }

    public class FailingHandler : IRequestHandler<Failing, string>
    {
        public Task<string> Handle(Failing request, CancellationToken cancellationToken) => throw new ArithmeticException();
    }

    public class CancellableHandler : IRequestHandler<Cancellable, string>
    {
        public Task<string> Handle(Cancellable request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult("ok");
        }
    }

    public class FirstBehaviour<TRequest, TResponse>(List<string> log) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            log.Add("first:in");
            var response = await next();
            log.Add("first:out");
            return response;
        }
    }

    public class SecondBehaviour<TRequest, TResponse>(List<string> log) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            log.Add("second:in");
            var response = await next();
            log.Add("second:out");
            return response;
        }
    }

    public class MarkedOnlyBehaviour<TRequest, TResponse>(List<string> log) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull, IMarked
    {
        public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            log.Add("marked");
            return next();
        }
    }

    public class ShortCircuitBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
            => Task.FromResult(default(TResponse)!);
    }
}
