using Microsoft.Extensions.Options;

namespace OutageWatch.Notifier.Infrastructure.Schedule;

public sealed class ScheduleOptions
{
    public const string SectionName = "Schedule";

    /// <summary>TimeZone is the zone DTEK publishes its schedule in.</summary>
    public string? TimeZone { get; set; }
}

internal sealed class ScheduleOptionsValidator : IValidateOptions<ScheduleOptions>
{
    public ValidateOptionsResult Validate(string? name, ScheduleOptions options)
    {
        var setting = $"{ScheduleOptions.SectionName}:{nameof(ScheduleOptions.TimeZone)}";

        if (string.IsNullOrWhiteSpace(options.TimeZone))
            return ValidateOptionsResult.Fail($"{setting} is required");

        return TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{setting} must be an existing time zone");
    }
}
