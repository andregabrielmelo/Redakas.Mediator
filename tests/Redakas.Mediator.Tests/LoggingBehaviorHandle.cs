using Microsoft.Extensions.Logging.Testing;

namespace Redakas.Mediator.Tests;

public class LoggingBehaviorHandle
{
    [Fact]
    public async Task LogsTheRequestsNameButNeverItsContents()
    {
        var logger = new FakeLogger<LoggingBehavior<RenameShopper, string?>>();
        var behavior = new LoggingBehavior<RenameShopper, string?>(logger);

        await behavior.Handle(
            new RenameShopper(1, "secret-name"),
            (_, _) => ValueTask.FromResult<string?>("secret-name"),
            TestContext.Current.CancellationToken
        );

        var records = logger.Collector.GetSnapshot();
        records.Select(record => record.Id.Id).ShouldBe([9001, 9002]);
        records.ShouldAllBe(record => record.Message.Contains(nameof(RenameShopper)));
        records.ShouldAllBe(record => !record.Message.Contains("secret-name"));
    }
}
