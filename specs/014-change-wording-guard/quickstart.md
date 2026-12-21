# Quickstart: перевірка фічі

```powershell
dotnet build OutageWatch.slnx
dotnet test --solution OutageWatch.slnx
```

Очікувано: збірка без попереджень; усі тести проходять; у diff жоден очікуваний текст у тестах повідомлень не змінено (C1, SC-002).

Перевірка захисту (вручну, не комітити):

1. Додати в `ScheduleChange.cs` вид `public sealed record DayRenamed(QueueId Queue, DateOnly Date) : QueueScheduleChange(Queue);`.
2. `dotnet test --solution OutageWatch.slnx --filter-method "*EveryChangeKind*"` — падає з назвою `DayRenamed` (немає зразка).
3. Додати зразок у фабрику тесту — тест падає знову з назвою `DayRenamed`: `ChangeSummary` кидає на несформульованому виді.
4. Відкотити зміни.
