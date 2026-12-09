using Microsoft.Extensions.DependencyInjection;
using OutageWatch.Notifier;

try
{
    using var host = NotifierHost.Build(args);
    await host.Services.GetRequiredService<CheckRunner>().RunAsync();
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Run failed: {ex.GetType().Name}");
    return 1;
}
