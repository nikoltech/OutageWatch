# Application

Use case "check → compare → notify" and the ports adapters implement. References Domain only.

## Ports

- `IScheduleSource` → `SourceResult`: `Ok(Snapshot)` / `Blocked` (WAF) / `ScheduleMissing` (no schedule on the page) / `Failed(Reason)`. Expected failures are results, never exceptions; `Reason` is a code without personal data.
- `IStateStore` — load / save the last `Snapshot` and the failure counter.
- `INotifier` — send a `Notification` (text + buttons).
- `IMessageFormatter` — message text for one channel; data (intervals, state) is shared, only rendering differs.
- `IRenderer` — deferred together with images; don't add it yet.

## Use case

- `CheckScheduleUseCase` (entry point `ICheckSchedule`) orchestrates one check per run.
- Save state only after a successful send (idempotency): a failed send must lead to a resend on the next run.
- `HealthPolicy`: exactly one "source unavailable" message when failures start and one "recovered" message when they end; driven by the failure counter in state.
