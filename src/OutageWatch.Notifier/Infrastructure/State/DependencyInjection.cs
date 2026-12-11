using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;

namespace OutageWatch.Notifier.Infrastructure.State;

public static class DependencyInjection
{
    public static IServiceCollection AddState(this IServiceCollection services) =>
        services.AddSingleton<IStateStore, InMemoryStateStore>();
}
