using Microsoft.EntityFrameworkCore;

namespace HealthChecks.UI.Data.Tests;

public class HealthChecksDbTests
{
    [Fact]
    public async Task HealthChecksDb_Primitive_Test()
    {
        var services = new ServiceCollection();
        services.AddDbContext<HealthChecksDb>(b => b.UseInMemoryDatabase(nameof(HealthChecksDb_Primitive_Test)));
        using var provider = services.BuildServiceProvider();
        var db = provider.GetRequiredService<HealthChecksDb>();
        (await db.Configurations.ToListAsync(cancellationToken: TestContext.Current.CancellationToken)).Count.ShouldBe(0);
        (await db.Executions.ToListAsync(cancellationToken: TestContext.Current.CancellationToken)).Count.ShouldBe(0);
        (await db.Failures.ToListAsync(cancellationToken: TestContext.Current.CancellationToken)).Count.ShouldBe(0);
        (await db.HealthCheckExecutionEntries.ToListAsync(cancellationToken: TestContext.Current.CancellationToken)).Count.ShouldBe(0);
        (await db.HealthCheckExecutionHistories.ToListAsync(cancellationToken: TestContext.Current.CancellationToken)).Count.ShouldBe(0);
    }
}
