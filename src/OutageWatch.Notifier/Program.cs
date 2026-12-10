using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Notifier;

try
{
    var host = NotifierHost.Build(args);
    // IHost declares only IDisposable; the implementation also disposes asynchronously
    await using var hostLifetime = (IAsyncDisposable)host;
    await using var scope = host.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<CheckRunner>().RunAsync();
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
