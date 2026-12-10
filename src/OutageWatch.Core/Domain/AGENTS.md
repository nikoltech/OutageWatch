# Domain

Schedule models and the rules that decide what counts as a change. Pure code: no I/O, no clock reads (take "now" as a parameter), no references.

## Models

- `QueueId`, `HourSlot` (`yes` / `no` / `first` / `second`, as in the stage 0 fixture; `yes` → on, `no` → off), `DaySchedule`, `AddressOutage` (type, reason, start, end).
- `QueueSchedule` — one sub-queue's schedule for today and tomorrow. Tomorrow may be absent (not published yet) — model it explicitly, not as an empty day.
- `Snapshot` — state at check time: the house's sub-queues (one or more, no upper limit, in DTEK's order), the address outage (absent if none), DTEK update time.

## Intervals

- Hourly slots merge into intervals of the same state; `first` / `second` split an hour at :30.
- Each interval has a duration (e.g. 2 h 30 min).
- Current state relative to "now": what is happening and until when ("no power until 18:00", "power until end of day").

## Diff

- `SnapshotDiff.Compare(old, new)` is a pure function returning a list of changes.
- Diff at interval level, not hours: a change carries the previous value so messages can show "was until 20:00".
- Sub-queues are matched by id; one appearing or disappearing is a change of its own (`QueueAdded` / `QueueRemoved`).

How intervals are rendered (emoji, strikethrough, per-channel markup) is not Domain's concern — see `context/message-format.md`.
