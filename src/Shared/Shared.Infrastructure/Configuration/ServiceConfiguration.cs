using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Common.Authentication;
using Shared.Common.Messaging;

namespace Shared.Infrastructure.Configuration;

public static class ServiceConfiguration
{
    public static IServiceCollection AddCommonServices(this IServiceCollection services, IConfiguration configuration)
    {
        // JWT Service
        var jwtSettings = configuration.GetSection("JwtSettings");
        services.AddSingleton<JwtService>(provider =>
            new JwtService(
                jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured"),
                jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer not configured"),
                jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience not configured"),
                int.Parse(jwtSettings["ExpirationInMinutes"] ?? "60")
            ));

        // Message Bus
        var rabbitMQConnection = configuration.GetConnectionString("RabbitMQ") ?? "amqp://guest:guest@localhost:5672/";
        services.AddSingleton<IMessageBus>(provider => new RabbitMQMessageBus(rabbitMQConnection));

        return services;
    }
}
