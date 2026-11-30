namespace HealthChecks.Publisher.HealthchecksIO.Tests;

public class RegistrationTests
{
    [Fact]
    public void Registers_a_singleton_for_each_destination_and_returns_the_builder()
    {
        var services = new ServiceCollection();
        var builder = services.AddHealthChecks();
        var destination = new Uri("https://hc-ping.com/00000000-0000-0000-0000-000000000001");

        builder.AddHealthchecksIoPublisher(destination).ShouldBeSameAs(builder);
        builder.AddHealthchecksIoPublisher(new Uri("https://monitor.example.net/ping/key/worker"));

        using var provider = services.BuildServiceProvider();
        var publishers = provider.GetServices<IHealthCheckPublisher>().ToArray();

        publishers.Length.ShouldBe(2);
        publishers[0].ShouldNotBeSameAs(publishers[1]);
        provider.GetServices<IHealthCheckPublisher>().ShouldBe(publishers);
    }

    [Theory]
    [InlineData("relative/path")]
    [InlineData("ftp://monitor.example.net/secret")]
    [InlineData("https://monitor.example.net/")]
    [InlineData("https://monitor.example.net/secret#fragment")]
    [InlineData("https://user@monitor.example.net/secret")]
    public void Rejects_invalid_ping_urls_without_repeating_the_url(string url)
    {
        var builder = new ServiceCollection().AddHealthChecks();

        var exception = Should.Throw<ArgumentException>(
            () => builder.AddHealthchecksIoPublisher(new Uri(url, UriKind.RelativeOrAbsolute)));

        exception.ParamName.ShouldBe("pingUrl");
        exception.Message.ShouldNotContain(url);
    }

    [Fact]
    public void Rejects_blank_destination_or_check_names()
    {
        var builder = new ServiceCollection().AddHealthChecks();
        var destination = new Uri("https://monitor.example.net/ping/secret");

        Should.Throw<ArgumentException>(() => builder.AddHealthchecksIoPublisher(destination, options => options.Name = " "));
        Should.Throw<ArgumentException>(() => builder.AddHealthchecksIoPublisher(destination, options => options.HealthCheckNames.Add(" ")));
    }
}
