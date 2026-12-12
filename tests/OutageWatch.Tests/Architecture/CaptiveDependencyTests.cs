using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Notifier.Hosting;

namespace OutageWatch.Tests.Architecture;

/// <summary>
/// CaptiveDependencyTests guard the lifetimes of the real composition: without them a singleton holding a
/// scoped or transient service goes unnoticed, because ValidateScopes misses transients.
/// </summary>
public class CaptiveDependencyTests
{
    private const string OwnNamespacePrefix = "OutageWatch.";

    [Fact]
    public void Composition_AllSingletons_DoNotDependOnShorterLivedServices()
    {
        var services = NotifierHost.CreateBuilder([]).Services;

        Assert.Empty(FindCaptiveDependencies(services));
    }

    [Fact]
    public void Composition_TelegramEnabled_AllSingletonsDoNotDependOnShorterLivedServices()
    {
        var services = NotifierHost.CreateBuilder(["--Telegram:Enabled=true"]).Services;

        Assert.Empty(FindCaptiveDependencies(services));
    }

    [Fact]
    public void Composition_StateEnabled_AllSingletonsDoNotDependOnShorterLivedServices()
    {
        var services = NotifierHost.CreateBuilder(["--State:Enabled=true"]).Services;

        Assert.Empty(FindCaptiveDependencies(services));
    }

    [Fact]
    public void FindCaptiveDependencies_SingletonOnSingleton_ReportsNothing()
    {
        ServiceCollection services = new();
        services.AddSingleton<Dependency>();
        services.AddSingleton<Consumer>();

        Assert.Empty(FindCaptiveDependencies(services));
    }

    [Fact]
    public void FindCaptiveDependencies_SingletonOnScoped_ReportsViolation()
    {
        ServiceCollection services = new();
        services.AddScoped<Dependency>();
        services.AddSingleton<Consumer>();

        var violation = Assert.Single(FindCaptiveDependencies(services));

        Assert.Contains(nameof(Consumer), violation);
        Assert.Contains(nameof(Dependency), violation);
    }

    [Fact]
    public void FindCaptiveDependencies_SingletonOnTransient_ReportsViolation()
    {
        ServiceCollection services = new();
        services.AddTransient<Dependency>();
        services.AddSingleton<Consumer>();

        Assert.Single(FindCaptiveDependencies(services));
    }

    [Fact]
    public void FindCaptiveDependencies_SingletonRegisteredByFactory_ReportsViolation()
    {
        ServiceCollection services = new();
        services.AddSingleton(_ => new Consumer(new Dependency()));

        Assert.Single(FindCaptiveDependencies(services));
    }

    private static List<string> FindCaptiveDependencies(IServiceCollection services)
    {
        List<string> violations = [];

        foreach (var singleton in OwnSingletons(services))
        {
            if (singleton.ImplementationFactory is not null)
            {
                violations.Add($"{singleton.ServiceType.Name}: registered by a factory, dependencies not checked");
                continue;
            }

            var constructors = singleton.ImplementationType?.GetConstructors() ?? [];
            foreach (var parameter in constructors.SelectMany(c => c.GetParameters()))
            {
                foreach (var dependency in Registrations(services, parameter.ParameterType))
                {
                    if (dependency.Lifetime != ServiceLifetime.Singleton)
                        violations.Add($"{singleton.ImplementationType!.Name} (singleton) depends on " +
                            $"{parameter.ParameterType.Name} ({dependency.Lifetime})");
                }
            }
        }

        return violations;
    }

    private static IEnumerable<ServiceDescriptor> OwnSingletons(IServiceCollection services) => services
        .Where(d => d is { Lifetime: ServiceLifetime.Singleton, IsKeyedService: false, ImplementationInstance: null })
        .Where(d => (d.ImplementationType ?? d.ServiceType).FullName!.StartsWith(OwnNamespacePrefix));

    private static IEnumerable<ServiceDescriptor> Registrations(IServiceCollection services, Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            return Registrations(services, type.GetGenericArguments()[0]);

        return services.Where(d => !d.IsKeyedService
            && (d.ServiceType == type || (type.IsGenericType && d.ServiceType == type.GetGenericTypeDefinition())));
    }

    private sealed class Dependency;

    private sealed class Consumer(Dependency dependency)
    {
        public Dependency Dependency => dependency;
    }
}
