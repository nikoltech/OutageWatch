using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Core.Application;

namespace OutageWatch.Core;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddSingleton<ICheckSchedule, CheckScheduleUseCase>();
        return services;
    }
}
