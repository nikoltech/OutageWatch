# Bug Fix: unknown-notification exception quotes the notification

- **Slug**: notification-error-privacy
- **Fixed**: 2026-12-21
- **Assessment**: ./assessment.md
- **Status**: applied

## Summary

The guard for an unknown notification kind now names only the type; the record, which may hold sub-queue ids, no longer reaches the exception message.

## Changes

| File | Change | Notes |
|------|--------|-------|
| `src/OutageWatch.Notifier/Infrastructure/Messengers/MessageText/MessageTextBuilder.cs` | modified | `(paramName, message)` overload; message names `notification.GetType().Name` |
| `tests/OutageWatch.Tests/Infrastructure/Messengers/MessageText/MessageTextBuilderServiceTests.cs` | added test | message names the kind, not the record |

## Diff Highlights

```csharp
_ => throw new ArgumentOutOfRangeException(nameof(notification), $"The notification kind {notification.GetType().Name} is not known."),
```

## Tests Added or Updated

- `MessageTextBuilderServiceTests.Build_UnknownNotification_MessageNamesOnlyTheKind` — the message contains `UnknownNotification` and not the record's `ToString()`.

## Local Verification

- `dotnet build OutageWatch.slnx` → succeeded, 0 warnings, 0 errors.
- `dotnet test --solution OutageWatch.slnx` → 478 total: 470 passed, 0 failed, 8 skipped (`Explicit` live tests).
- The new test run against the unfixed `MessageTextBuilder.cs` → failed (`Assert.DoesNotContain() Failure: Sub-string found`); fix restored afterwards.

## Deviations from Assessment

None. The existing `Build_UnknownNotification_Throws` is kept as is; the message check is a sibling test.

## Follow-ups

- None.
