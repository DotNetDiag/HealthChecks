namespace HealthChecks.Publisher.File.Tests;

public class RegistrationTests
{
    [Fact]
    public void Registers_a_singleton_and_returns_the_builder()
    {
        var services = new ServiceCollection();
        var builder = services.AddHealthChecks();

        builder.AddFilePublisher().ShouldBeSameAs(builder);

        using var provider = services.BuildServiceProvider();
        var publisher = provider.GetServices<IHealthCheckPublisher>().ShouldHaveSingleItem();
        publisher.ShouldBeOfType<FileHealthCheckPublisher>();
        provider.GetRequiredService<IHealthCheckPublisher>().ShouldBeSameAs(publisher);
        new FileHealthCheckPublisherOptions().FilePath.ShouldBe(Path.Combine(Path.GetTempPath(), "healthcheck"));
    }

    [Fact]
    public void Registers_multiple_file_publishers()
    {
        var services = new ServiceCollection();
        services.AddHealthChecks()
            .AddFilePublisher(options => options.FilePath = "live")
            .AddFilePublisher(options => options.FilePath = "ready");

        using var provider = services.BuildServiceProvider();
        provider.GetServices<IHealthCheckPublisher>().Count().ShouldBe(2);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Rejects_blank_file_paths(string path)
    {
        var builder = new ServiceCollection().AddHealthChecks();

        Should.Throw<ArgumentException>(() => builder.AddFilePublisher(options => options.FilePath = path));
    }

    [Fact]
    public void Rejects_blank_check_names()
    {
        var builder = new ServiceCollection().AddHealthChecks();

        Should.Throw<ArgumentException>(() => builder.AddFilePublisher(options => options.HealthCheckNames.Add(" ")));
    }
}
