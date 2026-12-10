using Azure.Identity;
using Azure.Messaging.ServiceBus;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Stashflow.Messaging.Inbox;
using Stashflow.Messaging.Outbox;
using Stashflow.Messaging.Routing;
using Stashflow.Messaging.Transport;
using Stashflow.Messaging.Transport.InMemory;
using Stashflow.Messaging.Transport.ServiceBus;

namespace Stashflow.Messaging;

public static class MessagingServiceCollectionExtensions
{
    public static IServiceCollection AddStashflowMessaging(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<MessageRouting> configureRoutes)
    {
        var section = configuration.GetSection(MessagingOptions.SectionName);
        var options = section.Get<MessagingOptions>() ?? new MessagingOptions();
        var routing = new MessageRouting();
        configureRoutes(routing);

        services.Configure<MessagingOptions>(section);
        services.AddSingleton(routing);
        services.TryAddSingleton(TimeProvider.System);

        if (options.Transport == MessagingTransport.InMemory)
        {
            services.AddSingleton<InMemoryTransport>();
            services.AddSingleton<IMessageTransport>(provider => provider.GetRequiredService<InMemoryTransport>());
        }
        else
        {
            services.AddSingleton(_ => CreateServiceBusClient(options.ServiceBus));
            services.AddSingleton<IMessageTransport, ServiceBusTransport>();
        }

        return services;
    }

    public static IServiceCollection AddOutbox<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        services.AddScoped<Outbox<TContext>>();
        services.AddSingleton<OutboxSignal<TContext>>();
        services.AddSingleton<OutboxSignalInterceptor<TContext>>();
        services.AddSingleton<OutboxDispatcher<TContext>>();
        services.AddHostedService<OutboxDispatcherService<TContext>>();
        return services;
    }

    public static IServiceCollection AddReceiver<TContext>(
        this IServiceCollection services,
        string queue,
        Action<ReceiverHandlers<TContext>> configureHandlers)
        where TContext : DbContext
    {
        var handlers = new ReceiverHandlers<TContext>(queue);
        configureHandlers(handlers);

        foreach (var handlerType in handlers.HandlerTypes)
        {
            services.TryAddScoped(handlerType);
        }

        services.AddSingleton(handlers);
        services.AddSingleton<InboxReceiver<TContext>>();
        services.AddHostedService<ReceiverHostedService<TContext>>();
        return services;
    }

    public static DbContextOptionsBuilder UseOutboxSignal<TContext>(
        this DbContextOptionsBuilder optionsBuilder,
        IServiceProvider services)
        where TContext : DbContext =>
        optionsBuilder.AddInterceptors(services.GetRequiredService<OutboxSignalInterceptor<TContext>>());

    private static ServiceBusClient CreateServiceBusClient(ServiceBusOptions options) =>
        options switch
        {
            { ConnectionString: { Length: > 0 } connectionString } => new ServiceBusClient(connectionString),
            { FullyQualifiedNamespace: { Length: > 0 } fullyQualifiedNamespace } =>
                new ServiceBusClient(fullyQualifiedNamespace, new DefaultAzureCredential()),
            _ => throw new InvalidOperationException(
                "Messaging:ServiceBus needs a FullyQualifiedNamespace or a ConnectionString."),
        };
}
