using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using web.Services.OpenAIService.Configuration;
using web.Services.OpenAIService.Interfaces;

namespace web.Services.OpenAIService;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOpenAIService(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpenAIOptions>()
            .Bind(configuration.GetSection(OpenAIOptions.SectionName))
            .Validate(OpenAIOptions.IsValid, "Invalid OpenAI configuration. Check URL, model, authentication and timeouts.")
            .ValidateOnStart();

        services.AddHttpClient<IOpenAIService, OpenAIService>(client =>
            client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(sp =>
            {
                var options = sp.GetRequiredService<IOptions<OpenAIOptions>>().Value;
                return new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    UseCookies = false,
                    ConnectTimeout = TimeSpan.FromSeconds(options.ConnectTimeoutSeconds),
                    MaxConnectionsPerServer = options.MaxConnectionsPerServer,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                    AutomaticDecompression = System.Net.DecompressionMethods.GZip |
                                             System.Net.DecompressionMethods.Deflate
                };
            })
            // Avoid factory logging request URLs (query parameters can contain private information).
            .RemoveAllLoggers();

        return services;
    }
}
