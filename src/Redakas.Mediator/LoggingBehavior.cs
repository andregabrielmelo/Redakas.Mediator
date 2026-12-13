using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.Logging;
using Redakas.Mediator.Logging;

namespace Redakas.Mediator;

/// <summary>
/// Logs every command and query through the Mediator pipeline, by name only, with how long it took.
/// Requests carry passwords, codes and personal data, and responses carry personal data, none of
/// which belongs in logs: never log the request, the response or their properties.
/// </summary>
/// <remarks>
/// Register it in Mediator's options: <c>options.PipelineBehaviors = [typeof(LoggingBehavior&lt;,&gt;)];</c>.
/// </remarks>
public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger
) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IMessage
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger = logger;

    public async ValueTask<TResponse> Handle(
        TRequest message,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(next);

        LogMessages.HandlingRequest(_logger, typeof(TRequest).Name);
        var started = Stopwatch.GetTimestamp();

        var response = await next(message, cancellationToken).ConfigureAwait(false);

        LogMessages.HandledRequest(
            _logger,
            typeof(TRequest).Name,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds
        );
        return response;
    }
}
