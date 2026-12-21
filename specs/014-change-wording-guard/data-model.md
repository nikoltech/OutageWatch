# Data Model: Зміна графіка не зникає з повідомлення мовчки

Лише `src/OutageWatch.Core/Domain/ScheduleChange.cs`. Поля кожного виду не змінюються; змінюється тільки база.

| Вид | База до | База після | Поля |
|-----|---------|------------|------|
| `QueueChange` (новий, abstract) | — | `ScheduleChange` | `Queue` |
| `DayPublished` | `ScheduleChange` | `QueueChange` | `Queue`, `Date` |
| `DayWithdrawn` | `ScheduleChange` | `QueueChange` | `Queue`, `Date` |
| `OutageAdded` | `ScheduleChange` | `QueueChange` | `Queue`, `Date`, `Interval` |
| `OutageRemoved` | `ScheduleChange` | `QueueChange` | `Queue`, `Date`, `Interval` |
| `OutageChanged` | `ScheduleChange` | `QueueChange` | `Queue`, `Date`, `Previous`, `Current` |
| `QueueAdded` | `ScheduleChange` | без змін | `Queue` |
| `QueueRemoved` | `ScheduleChange` | без змін | `Queue` |
| `AddressOutageChanged` | `ScheduleChange` | без змін | `Previous`, `Current` |

`QueueAdded` / `QueueRemoved` мають `Queue`, але не стають `QueueChange`: це зміна складу підчерг будинку, а не зміна всередині підчерги; у списку «Що змінилося» вони не показуються (Q1). Якби вони стали `QueueChange`, `ChangeSummary` вважав би їх зміною підчерги й для непоказаних підчерг писав би «є зміни» — це змінило б текст (C1).

Стан (`StateDto`) зберігає знімки, не зміни, — формат стану не змінюється.
