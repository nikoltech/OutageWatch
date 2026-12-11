using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier.Hosting;
using OutageWatch.Notifier.Runner;

IHost? host = null;
try
{
    host = NotifierHost.Build(args);

    await using var scope = host.Services.CreateAsyncScope();

    await scope.ServiceProvider.GetRequiredService<CheckRunner>()
        .RunAsync();

    return 0;
}
catch (OptionsValidationException ex)
{
    Console.Error.WriteLine($"Invalid configuration: {string.Join("; ", ex.Failures)}");
    return 1;
}
catch (Exception ex)
{
    var report = $"Run failed:{Environment.NewLine}{FailureReport.Describe(ex)}";
    var logger = host?.Services.GetService<ILoggerFactory>()?.CreateLogger("OutageWatch.Notifier");
    if (logger is null)
    {
        Console.Error.WriteLine(report);
    }
    else
    {
#pragma warning disable CA1873 // Avoid potentially expensive logging
        logger.LogCritical("{Report}", report);
#pragma warning restore CA1873 // Avoid potentially expensive logging
    }

    return 1;
}
finally
{
    host?.Dispose();
}
