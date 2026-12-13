using Microsoft.Extensions.Logging;

namespace Redakas.Mediator.Logging;

/// <summary>
/// The package's source-generated log messages. Its event ids are the 9000s, so they don't clash
/// with an application's own.
/// </summary>
internal static partial class LogMessages
{
    [LoggerMessage(
        EventId = 9001,
        Level = LogLevel.Information,
        Message = "Handling {RequestName}"
    )]
    public static partial void HandlingRequest(ILogger logger, string requestName);

    [LoggerMessage(
        EventId = 9002,
        Level = LogLevel.Information,
        Message = "Handled {RequestName} in {ElapsedMilliseconds} ms"
    )]
    public static partial void HandledRequest(
        ILogger logger,
        string requestName,
        long elapsedMilliseconds
    );

    [LoggerMessage(EventId = 9003, Level = LogLevel.Debug, Message = "Cache miss for {CacheKey}")]
    public static partial void CacheMiss(ILogger logger, string cacheKey);
}
