using Microsoft.Extensions.DependencyInjection;
using TeamChat.Contexts.Messaging.Application;
using TeamChat.Contexts.Presence.Application;
using TeamChat.Contexts.Presence.Domain;
using TeamChat.Shared.Events;
using TeamChat.Shared.Realtime;
using TeamChat.Contexts.Identity.Application;

namespace TeamChat.Contexts;

public static class DependencyInjection
{
    /// <summary>Registers the application services of every bounded context.</summary>
    public static IServiceCollection AddContexts(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        // Messaging
        services.AddScoped<MessageService>();
        // Identity
        services.AddScoped<PasswordHasher>();
        services.AddScoped<PasswordValidator>();
        services.AddScoped<VerificationCodeGenerator>();
        services.AddScoped<EmailValidator>();
        services.AddScoped<RegistrationService>();

        // Presence (in memory, one roster per server)
        services.AddSingleton<PresenceRoster>();
        services.AddScoped<PresenceService>();
        services.AddScoped<IEventHandler<ConnectionOpened>>(sp => sp.GetRequiredService<PresenceService>());
        services.AddScoped<IEventHandler<ConnectionClosed>>(sp => sp.GetRequiredService<PresenceService>());

        return services;
    }
}
