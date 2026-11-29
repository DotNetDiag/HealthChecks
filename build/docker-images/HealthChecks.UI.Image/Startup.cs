using HealthChecks.UI.Image.Configuration;
using HealthChecks.UI.Image.PushService;

namespace HealthChecks.UI.Image;

public class Startup
{
    public Startup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        services
            .AddHealthChecksUI()
            .AddStorageProvider(Configuration)
            .AddMvc();

        if (bool.TryParse(Configuration[PushServiceKeys.ENABLED], out bool enabled) && enabled)
        {
            if (string.IsNullOrEmpty(Configuration[PushServiceKeys.PUSH_ENDPOINT_SECRET]))
            {
                throw new Exception($"{PushServiceKeys.PUSH_ENDPOINT_SECRET} environment variable has not been configured");
            }

            services.AddTransient<HealthChecksPushService>();
        }
    }

    public void Configure(IApplicationBuilder app)
    {
        app.UseRouting()
            .UseEndpoints(config =>
            {
                config.MapHealthChecksUI(Configuration);
                config.MapDefaultControllerRoute();
            });
    }
}
