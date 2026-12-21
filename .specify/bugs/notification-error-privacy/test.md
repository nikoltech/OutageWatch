# Bug Verification: unknown-notification exception quotes the notification

- **Slug**: notification-error-privacy
- **Tested**: 2026-12-21
- **Assessment**: ./assessment.md
- **Fix**: ./fix.md
- **Result**: verified

## Summary

The reproduction no longer reproduces: for an unknown kind the exception message names only the type, without the record's `ToString()`. Build and full suite pass; no regressions.

## Checks Performed

| Check | Command / Action | Result | Notes |
|-------|------------------|--------|-------|
| Reproduction (pre-fix) | new test against the unfixed `MessageTextBuilder.cs` | fail (expected) | `Assert.DoesNotContain() Failure: Sub-string found` — recorded in `fix.md` |
| Reproduction (post-fix) | `dotnet test --solution OutageWatch.slnx --filter-method "*Build_UnknownNotification*"` | pass | 2 of 2: `_Throws` and `_MessageNamesOnlyTheKind` |
| Regression suite | `dotnet test --solution OutageWatch.slnx` | pass | 478 total: 470 passed, 0 failed, 8 skipped (all `Explicit`) |
| Build / analyzers | `dotnet build OutageWatch.slnx` | pass | 0 warnings, 0 errors |

## Output Excerpts

```text
итог: 2  сбой: 0  успешно: 2
Сводка тестового запуска: Пройден!  итог: 478  сбой: 0  успешно: 470  пропущено: 8
Предупреждений: 0  Ошибок: 0
```

## Residual Risks

- The production path is unreachable today (all seven kinds are handled), so the check runs on a test-only subtype; this is the only way to exercise it.

## Recommendation

Close the bug — verified by the automated reproduction and the full suite.
