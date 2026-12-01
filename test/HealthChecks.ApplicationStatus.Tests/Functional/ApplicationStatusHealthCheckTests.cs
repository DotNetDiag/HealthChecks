namespace HealthChecks.ApplicationStatus.Tests.Functional;

public class applicationstatus_healthcheck_should
{
    [Fact]
    public async Task be_healthy_if_application_is_not_stopped()
    {
        using var sut = new ApplicationStatusHealthCheck(new TestHostApplicationLifeTime());
        var result = await sut.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
        result.ShouldBe(HealthCheckResult.Healthy());
    }

    [Theory]
    [InlineData(HealthStatus.Unhealthy)]
    [InlineData(HealthStatus.Degraded)]
    public async Task report_configured_failure_status_if_application_is_stopped(HealthStatus failureStatus)
    {
        var lifetime = new TestHostApplicationLifeTime();
        using var sut = new ApplicationStatusHealthCheck(lifetime);
        lifetime.StopApplication();

        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration("applicationstatus", sut, failureStatus, tags: null)
        };
        var result = await sut.CheckHealthAsync(context, TestContext.Current.CancellationToken);

        result.Status.ShouldBe(failureStatus);
    }
}
