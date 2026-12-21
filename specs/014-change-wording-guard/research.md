# Research: Зміна графіка не зникає з повідомлення мовчки

## Рішення 1. Підчерга — у спільній базі змін підчерги

- **Decision**: у `ScheduleChange.cs` додати `public abstract record QueueScheduleChange(QueueId Queue) : ScheduleChange;`; `DayPublished`, `DayWithdrawn`, `OutageAdded`, `OutageRemoved`, `OutageChanged` наслідують її й передають `Queue` у базу: `DayPublished(QueueId Queue, DateOnly Date) : QueueScheduleChange(Queue)`.
- **Rationale**: позиційний параметр, переданий у базу, не створює нової властивості; поля, порядок деконструкції, рівність і `ToString` за значеннями лишаються ті самі (C2, FR-005). Код повідомлень читає підчергу через `change is QueueScheduleChange { Queue: var queue }` — без зіставлення «вид → підчерга».
- **Alternatives considered**: інтерфейс `IQueueChange` — те саме, але гірше читається в pattern matching і не дає спільної рівності; лишити `QueueOf` із винятком (варіант B з clarify) — відкинуто власником; назва `QueueChange` — відкинута: підказує, що туди належить усе з полем `Queue`, зокрема `QueueAdded`, хоча це зміна складу підчерг, а не графіка підчерги.

## Рішення 2. Перелік видів «не показується» — гілка switch у `Describe`

- **Decision**: `ChangeSummary.Describe` має явну гілку `QueueAdded or QueueRemoved or AddressOutageChanged => null` (Q1, Q2), а `_ => throw new ArgumentOutOfRangeException(...)` замість `_ => null`.
- **Rationale**: позначка «не показується» живе там само, де формулювання, — одне місце для одного рішення (FR-002); стиль збігається з `MessageTextBuilder.Build`.
- **Alternatives considered**: окремий `HashSet<Type>` пропущених видів — друге місце, яке треба тримати в лад зі switch; позначка в домені — відкинута в clarify.

## Рішення 3. Тест повноти — перелік видів через рефлексію + зразок кожного

- **Decision**: тест в `Architecture/` знаходить усі неабстрактні нащадки `ScheduleChange` у збірці Core; для кожного бере зразок із тестової фабрики (switch по типу, `_ => ` провал з назвою типу) і подає його в `ChangeSummary.Lines`; виняток з `Lines` тест перетворює на провал із назвою типу. Тест падає, якщо для виду немає зразка (розробник додав вид) або `Lines` кидає (вид не сформульований і не позначений).
- **Rationale**: рефлексія лише по публічних типах — не суперечить правилу про non-public members; зразок потрібен, бо `ChangeSummary` приймає екземпляр, а `GetUninitializedObject` дав би `null` у полях. Разом з рішенням 2 це A + B з clarify.
- **Alternatives considered**: покладатися на наявні тести текстів — новий вид у них не з'явиться сам; згенерувати екземпляр рефлексією через конструктор — крихко для полів-records (`Interval`, `AddressOutage?`).

## Рішення 4. `Span` переїжджає в `TextFormat`

- **Decision**: `ChangeSummary.Span(Interval)` → `TextFormat.Span(Interval)`; виклики в `ChangeSummary` і `ScheduleText` переходять на нього.
- **Rationale**: `TextFormat` — спільні формати тексту; після цього `ScheduleText` звертається до `ChangeSummary` лише за рядками списку (`Lines`), а не за форматом чи підчергою (разом з рішенням 1).
- **Alternatives considered**: метод розширення на `Interval` у домені — домен не знає про формат тексту.

## Паралельність

Фіча мала: 4 продакшн-файли й 1 новий тестовий. Незалежно можна вести лише тест повноти (новий файл) паралельно зі змінами в `MessageText`, обидва — після зміни домену. Зміни в `MessageText` теж ідуть окремими кроками (підчерга й виняток, потім `Span`), але послідовно: вони правлять ті самі файли (`ChangeSummary.cs`, `ScheduleText.cs`).
