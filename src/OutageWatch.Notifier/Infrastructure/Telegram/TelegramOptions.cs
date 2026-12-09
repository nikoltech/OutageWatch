using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Infrastructure.Telegram;

public sealed class TelegramOptions
{
    public const string SectionName = "Telegram";

    public bool Enabled { get; set; }
    public string? BotToken { get; set; }
    public string? ChatId { get; set; }
}

internal sealed class TelegramOptionsValidator : IValidateOptions<TelegramOptions>
{
    public ValidateOptionsResult Validate(string? name, TelegramOptions options)
    {
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.BotToken))
        {
            failures.Add($"{TelegramOptions.SectionName}:{nameof(TelegramOptions.BotToken)} is required when {TelegramOptions.SectionName}:{nameof(TelegramOptions.Enabled)} is true");
        }

        if (string.IsNullOrWhiteSpace(options.ChatId))
        {
            failures.Add($"{TelegramOptions.SectionName}:{nameof(TelegramOptions.ChatId)} is required when {TelegramOptions.SectionName}:{nameof(TelegramOptions.Enabled)} is true");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
