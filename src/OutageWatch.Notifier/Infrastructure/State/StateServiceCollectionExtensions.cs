using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace OutageWatch.Notifier.Infrastructure.State;

public static class StateServiceCollectionExtensions
{
    public static IServiceCollection AddState(this IServiceCollection services, IConfiguration config) => services;
}
