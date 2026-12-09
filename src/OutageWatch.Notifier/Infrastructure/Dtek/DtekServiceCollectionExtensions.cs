using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace OutageWatch.Notifier.Infrastructure.Dtek;

public static class DtekServiceCollectionExtensions
{
    public static IServiceCollection AddDtek(this IServiceCollection services, IConfiguration config) => services;
}
