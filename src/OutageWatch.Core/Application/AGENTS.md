# Application

Use case "check → compare → notify" and the ports adapters implement. References Domain only.

## Ports

- `IScheduleSource` → `SourceResult`: `Ok(Snapshot)` / `Blocked` (WAF) / `ScheduleMissing` (no schedule on the page) / `Unavailable(Reason)` (temporary failure) / `Failed(Reason)` (permanent). Expected failures are results, never exceptions; `Reason` is a code without personal data.
- `IStateStore` — `LoadAsync` (null: no state yet) / `SaveAsync` of `CheckState` (last `Snapshot`, `FailingSince`, `Alerted`, `BlockedAt`); failures are exceptions; nothing store-specific.
- `INotifier` — `SendAsync(Notification)` → `bool`: `Notification` is data without markup, each with `CheckedAt`; `false` is an expected send failure, anything else throws.
- `IRenderer` — deferred together with images; don't add it yet.

## Use case

- `CheckScheduleUseCase` (entry point `ICheckSchedule`) orchestrates one check per run.
- Save state only after a successful send (idempotency): a failed send must lead to a resend on the next run.
- Address outage: `AddressOutageChanged` is split off the schedule changes into its own `UnscheduledOutage` (appeared or changed) or `UnscheduledOutageEnded` (gone); order in a run: `QueuesChanged`, outage, `ScheduleChanged`; the first run sends `CurrentSchedule`, then `UnscheduledOutage` if there is one.
- `HealthPolicy`: pure decision (`FailingSince`, `Alerted`, result, now) → new streak and an optional message: `Failed` is announced at once, temporary failures after `Health:AlertAfter`, recovery once after an announced streak.
- Pause: if `BlockedAt` is set and `now - BlockedAt < Health:BlockedPause`, the run neither calls the source nor sends nor saves; `BlockedAt` is `now` after a `Blocked` result and null after any other.
- Time: the use case reads the clock only through `TimeProvider`; Application knows no time zone.
