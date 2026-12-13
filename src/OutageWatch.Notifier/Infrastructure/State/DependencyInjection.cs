using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OutageWatch.Core.Application;
using OutageWatch.Notifier.Configuration;
using OutageWatch.Notifier.Infrastructure.Resilience;
using OutageWatch.Notifier.Infrastructure.State.GitHub;
using Polly;

namespace OutageWatch.Notifier.Infrastructure.State;

public static class DependencyInjection
{
    private const string GitHubApiUrl = "https://api.github.com";
    private const string GitHubApiVersion = "2022-11-28";
    private const string UserAgent = "OutageWatch";

    public static IServiceCollection AddState(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<StateOptions, StateOptionsValidator>(config, StateOptions.SectionName);

        // an unparsable flag is reported by the options validation; here it only means "off"
        var enabledKey = $"{StateOptions.SectionName}:{nameof(StateOptions.Enabled)}";

        if (!bool.TryParse(config[enabledKey], out var enabled) || !enabled)
            return services.AddSingleton<IStateStore, InMemoryStateStore>();

        services.AddValidatedOptions<GitHubStateOptions, GitHubStateOptionsValidator>(config, GitHubStateOptions.SectionName);
        services.AddResilienceOptions(config);

        services.AddHttpClient(
            GitHubVariableStateStore.HttpClientName,
            (provider, client) =>
            {
                client.BaseAddress = new Uri(GitHubApiUrl);
                client.DefaultRequestHeaders.Authorization = new("Bearer", provider.GetRequiredService<IOptions<GitHubStateOptions>>().Value.PAT);
                client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", GitHubApiVersion);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            });

        services.AddResiliencePipeline(
            GitHubVariableStateStore.PipelineName,
            (builder, context) => GitHubVariableStateStore.ConfigurePipeline(
                builder,
                context.ServiceProvider.GetRequiredService<IOptions<ResilienceOptions>>().Value,
                context.ServiceProvider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<StateCodec>();
        services.AddSingleton<IStateStore, GitHubVariableStateStore>();
        return services;
    }
}
