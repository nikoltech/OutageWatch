using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Infrastructure.Messengers.Telegram;

public sealed class TelegramOptions
{
    public const string SectionName = "Telegram";

    public bool Enabled { get; set; }
    public string? BotToken { get; set; }
    public string? ChatId { get; set; }
}

internal sealed class TelegramOptionsValidator : IValidateOptions<TelegramOptions>
{
    private const string EnabledName = $"{TelegramOptions.SectionName}:{nameof(TelegramOptions.Enabled)}";

    public ValidateOptionsResult Validate(string? name, TelegramOptions options)
    {
        if (!options.Enabled)
            return ValidateOptionsResult.Success;

        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.BotToken))
            failures.Add(RequiredWhenEnabled(nameof(TelegramOptions.BotToken)));

        if (string.IsNullOrWhiteSpace(options.ChatId))
            failures.Add(RequiredWhenEnabled(nameof(TelegramOptions.ChatId)));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static string RequiredWhenEnabled(string setting) =>
        $"{TelegramOptions.SectionName}:{setting} is required when {EnabledName} is true";
}
