using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Stashflow.Messaging.Routing;

namespace Stashflow.Messaging.Tests.TestModule;

internal sealed class TestModuleServices
{
    private readonly Dictionary<string, string?> _settings = new() { ["Messaging:Transport"] = "InMemory" };
    private readonly List<IInterceptor> _interceptors = [];
    private readonly List<Action<IServiceCollection>> _registrations = [];
    private Action<MessageRouting> _routes = _ => { };

    public TestModuleServices WithSetting(string key, string value)
    {
        _settings[key] = value;
        return this;
    }

    public TestModuleServices WithServiceBus(string connectionString) =>
        WithSetting("Messaging:Transport", "ServiceBus")
            .WithSetting("Messaging:ServiceBus:ConnectionString", connectionString);

    public TestModuleServices WithRoutes(Action<MessageRouting> routes)
    {
        _routes = routes;
        return this;
    }

    public TestModuleServices WithInterceptor(IInterceptor interceptor)
    {
        _interceptors.Add(interceptor);
        return this;
    }

    public TestModuleServices With(Action<IServiceCollection> registration)
    {
        _registrations.Add(registration);
        return this;
    }

    public async Task<ServiceProvider> BuildAsync(string connectionString, CancellationToken cancellationToken)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(_settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddStashflowMessaging(configuration, _routes);
        services.AddOutbox<TestModuleDbContext>();
        services.AddDbContext<TestModuleDbContext>((provider, options) => options
            .UseSqlServer(connectionString)
            .UseOutboxSignal<TestModuleDbContext>(provider)
            .AddInterceptors(_interceptors));

        foreach (var registration in _registrations)
        {
            registration(services);
        }

        var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TestModuleDbContext>().Database.EnsureCreatedAsync(cancellationToken);
        return provider;
    }

    public static MessageContext NewMessageContext() => new(Guid.CreateVersion7(), Guid.CreateVersion7());

    public static THostedService HostedService<THostedService>(IServiceProvider services)
        where THostedService : IHostedService =>
        services.GetServices<IHostedService>().OfType<THostedService>().Single();
}
