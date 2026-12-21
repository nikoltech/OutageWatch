# Bug Assessment: unknown-notification exception quotes the notification

- **Slug**: notification-error-privacy
- **Created**: 2026-12-21
- **Source**: pasted text (found while reviewing feature 014; same pattern fixed in `ChangeSummary.Describe` there)
- **Verdict**: valid
- **Severity**: low

## Report (verbatim or summarized)

> `MessageTextBuilder.Build` (`src/OutageWatch.Notifier/Infrastructure/Messengers/MessageText/MessageTextBuilder.cs:20`) throws `new ArgumentOutOfRangeException(nameof(notification), notification, "The notification kind is not known.")`. Passing the value puts the record's `ToString()` into the exception message; a `Notification` carries a `Snapshot` with sub-queue ids (`QueueId`), and `context/privacy.md` forbids the sub-queue in error texts (an unhandled exception reaches the public GitHub Actions log). Expected: name only the type. Also check `src/` for other throws or logs passing a record holding a `QueueId` or `Snapshot` as the value; report them, fix only this one.

## Symptom

For a `Notification` subtype the switch does not handle, the exception's `Message` ends with `Actual value was <record ToString()>`, which prints every member, sub-queue ids included. Expected: the message names only the notification type.

## Reproduction

1. Call `MessageTextBuilder.Build` with a `Notification` subtype outside the switch (as `Build_UnknownNotification_Throws` does with a test-only record).
2. Read `ArgumentOutOfRangeException.Message`: it contains the record's `ToString()`.

In production the arm is unreachable today: all seven subtypes in `Notification.cs` are handled. It fires only when a new subtype is added without a matching arm.

## Suspected Code Paths

- `src/OutageWatch.Notifier/Infrastructure/Messengers/MessageText/MessageTextBuilder.cs:20` — passes `notification` as `actualValue`.
- `src/OutageWatch.Notifier/Hosting/FailureReport.cs` — the top-level handler in `Program.cs` logs only the exception type and stack trace, not `Message`. So the current path to the public log does not carry the value; the leak is latent (any other place that prints `Message` — a future log line, test output, `ToString()` of the exception — would show it).

## Root Cause Hypothesis

The guard uses the `(paramName, actualValue, message)` overload, which appends `actualValue.ToString()` to the message; for a record that is the full member dump. It breaks `.claude/rules/dotnet/code.md` («Guards»: name the value unless it is private) and `context/privacy.md` (no sub-queue in error texts). Confidence: high.

## Proposed Remediation

**Preferred**: use the `(paramName, message)` overload and name only the type, the same shape as `ChangeSummary.Describe` on 014:

```csharp
_ => throw new ArgumentOutOfRangeException(nameof(notification), $"The notification kind {notification.GetType().Name} is not known."),
```

**Alternatives**:
- `UnreachableException` — loses the "argument out of range" contract the existing test pins; no gain.

**Files likely to change**:
- `src/OutageWatch.Notifier/Infrastructure/Messengers/MessageText/MessageTextBuilder.cs`
- `tests/OutageWatch.Tests/Infrastructure/Messengers/MessageText/MessageTextBuilderServiceTests.cs`

**Tests to add or update**:
- Extend `Build_UnknownNotification_Throws` (or add a sibling): the message names `UnknownNotification` and does not contain the record's `ToString()`.

## Risks & Considerations

- No behaviour change for handled kinds; only the text of an unreachable-today exception.
- `FailureReport` omitting `Message` is the existing safety net; this fix does not rely on it.

## Other throws and logs in `src/` (checked, not changed)

None passes a record holding a `QueueId` or `Snapshot` as a value:

- Logs (`CheckScheduleUseCase`, `LogNotifier`, `TelegramNotifier`, `ScheduleSource`, `GitHubVariableStateStore`, `CheckRunner`) pass only kind names, exception type names, times or the DTEK rejected date.
- `QueueId.cs:12` names the expected shape, not the value.
- `Snapshot.cs:14,17,22` — fixed texts, no values.
- `DaySchedule.cs:42` passes a `TimeSpan`, `:53` an `HourSlot` enum; `DaySchedule.cs:13` and `QueueSchedule.cs:9` quote counts and dates — none private.
- `CheckState.cs:19,23`, `StateDto.cs:50` — fixed texts.
- `Program.cs:36` logs `FailureReport` (type + stack trace only).

## Open Questions

- None.
