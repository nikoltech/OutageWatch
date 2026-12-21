# Data Model: Зміна графіка не зникає з повідомлення мовчки

Лише `src/OutageWatch.Core/Domain/ScheduleChange.cs`. Поля кожного виду не змінюються; змінюється тільки база.

| Вид | База до | База після | Поля |
|-----|---------|------------|------|
| `QueueScheduleChange` (новий, abstract) | — | `ScheduleChange` | `Queue` |
| `DayPublished` | `ScheduleChange` | `QueueScheduleChange` | `Queue`, `Date` |
| `DayWithdrawn` | `ScheduleChange` | `QueueScheduleChange` | `Queue`, `Date` |
| `OutageAdded` | `ScheduleChange` | `QueueScheduleChange` | `Queue`, `Date`, `Interval` |
| `OutageRemoved` | `ScheduleChange` | `QueueScheduleChange` | `Queue`, `Date`, `Interval` |
| `OutageChanged` | `ScheduleChange` | `QueueScheduleChange` | `Queue`, `Date`, `Previous`, `Current` |
| `QueueAdded` | `ScheduleChange` | без змін | `Queue` |
| `QueueRemoved` | `ScheduleChange` | без змін | `Queue` |
| `AddressOutageChanged` | `ScheduleChange` | без змін | `Previous`, `Current` |

`QueueAdded` / `QueueRemoved` мають `Queue`, але не стають `QueueScheduleChange`: це зміна складу підчерг будинку, а не зміна всередині підчерги; у списку «Що змінилося» вони не показуються (Q1). Якби вони стали `QueueScheduleChange`, `ChangeSummary` вважав би їх зміною підчерги й для непоказаних підчерг писав би «є зміни» — це змінило б текст (C1); таку помилку ловить наявний тест `Build_QueueAddedOrRemoved_AddsNoLinesAndNoList`.

Стан (`StateDto`) зберігає знімки, не зміни, — формат стану не змінюється.
