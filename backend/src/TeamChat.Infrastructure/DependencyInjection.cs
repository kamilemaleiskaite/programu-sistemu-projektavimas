using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TeamChat.Contexts.Messaging.Domain;
using TeamChat.Contexts.Presence.Domain;
using TeamChat.Infrastructure.Events;
using TeamChat.Infrastructure.Persistence;
using TeamChat.Infrastructure.Realtime;
using TeamChat.Shared.Events;
using TeamChat.Shared.Realtime;
using TeamChat.Contexts.Identity.Domain;
using Microsoft.Extensions.Options;
using TeamChat.Contexts.Identity.Application;
using TeamChat.Infrastructure.Email;

namespace TeamChat.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Implements the ports of the contexts (design 5.1 point 5, ports and adapters).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TeamChat")
            ?? throw new InvalidOperationException("Connection string 'TeamChat' is not configured.");

        services.AddDbContext<TeamChatDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        // Identity
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IVerificationCodeRepository, VerificationCodeRepository>();
        services.AddScoped<IIdentityUnitOfWork, EfUnitOfWork>();

        // Email
        services.Configure<EmailSettings>(settings =>
        {
            var section = configuration.GetSection(EmailSettings.SectionName);

            settings.Host = section["Host"] ?? string.Empty;
            settings.Port = int.TryParse(section["Port"], out var port) ? port : 587;
            settings.SenderName = section["SenderName"] ?? "TeamChat";
            settings.SenderEmail = section["SenderEmail"] ?? string.Empty;
            settings.Username = section["Username"] ?? string.Empty;
            settings.Password = section["Password"] ?? string.Empty;
        });
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        
        services.AddScoped<IEventBus, InMemoryEventBus>();

        services.AddSingleton<IConnectionRegistry, ConnectionRegistry>();
        services.AddScoped<RealtimeBroadcaster>();
        services.AddScoped<IEventHandler<MessageSent>>(sp => sp.GetRequiredService<RealtimeBroadcaster>());
        services.AddScoped<IEventHandler<PresenceChanged>>(sp => sp.GetRequiredService<RealtimeBroadcaster>());

        return services;
    }

    /// <summary>Applies pending migrations at start-up so `docker compose up` needs no manual step.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TeamChatDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    public static async Task<bool> CanReachDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TeamChatDbContext>().Database.CanConnectAsync(cancellationToken);
    }
}
