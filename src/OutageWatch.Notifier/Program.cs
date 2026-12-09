using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier;

try
{
    using var host = NotifierHost.Build(args);
    await host.Services.GetRequiredService<CheckRunner>().RunAsync();
    return 0;
}
catch (OptionsValidationException ex)
{
    Console.Error.WriteLine($"Invalid configuration: {string.Join("; ", ex.Failures)}");
    return 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Run failed: {ex.GetType().Name}");
    return 1;
}
