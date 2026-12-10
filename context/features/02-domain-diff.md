# 2. Domain і диф графіків

Складність: середня

## Мета

Моделі графіка й адресного відключення, склейка годин в інтервали і диф двох знімків: чисті функції в `Core/Domain` з тестами, на які спиратимуться джерело ДТЕК, форматувальники й сценарій.

## Межі

Входить:
- Моделі (`public`, `OutageWatch.Core.Domain`):
  - `QueueId` — назва підчерги як у ДТЕК (`GPVn.m`), з перевіркою формату.
  - `HourSlot { Yes, No, First, Second }`: `First` — без світла перші 30 хв години, `Second` — другі; година `1` — 00:00–01:00.
  - `DaySchedule(DateOnly Date, IReadOnlyList<HourSlot> Hours)` — рівно 24 години.
  - `PowerState { On, Off }`; `Interval(TimeSpan Start, TimeSpan End, PowerState State)` з `Duration`; кінець дня — `24:00`.
  - `AddressOutage(string Type, string Reason, DateTime Start, DateTime? End)` — рядки як у ДТЕК, без тлумачення.
  - `Snapshot(QueueId Queue, DaySchedule Today, DaySchedule? Tomorrow, AddressOutage? AddressOutage, DateTime UpdatedAt)`; `Tomorrow == null` — «ще не опублікований».
- Час — київський локальний (`DateOnly`, `TimeSpan`, `DateTime`); часових поясів у Domain немає, «зараз» — параметр.
- `DaySchedule.Intervals`: суміжні півгодини з однаковим станом склеєні; інтервали покривають 00:00–24:00 без проміжків.
- `DaySchedule.IntervalAt(TimeSpan time)` — інтервал, що містить момент; «до коли» береться з його `End`, у межах дня (`24:00` — «до кінця дня»).
- `SnapshotDiff.Compare(Snapshot old, Snapshot new)` → `IReadOnlyList<ScheduleChange>`, впорядкований за датою, потім за початком:
  - Дні зіставляються за датою, а не за позицією «сьогодні/завтра».
  - Порівнюються лише інтервали `Off`; інтервали `On` — їхнє доповнення.
  - Зміни: `DayPublished(Date)`, `DayWithdrawn(Date)`, `OutageAdded(Date, Interval)`, `OutageRemoved(Date, Interval)`, `OutageChanged(Date, Interval Previous, Interval Current)`, `AddressOutageChanged(AddressOutage? Previous, AddressOutage? Current)`.
  - Новий інтервал `Off`, що перетинається зі старими, але має інші межі → `OutageChanged`; `Previous` — проміжок від найранішого початку до найпізнішого кінця перетнутих старих. Без перетину → `OutageAdded` / `OutageRemoved`.
- Тести в `tests/OutageWatch.Tests/Domain/` на кожен пункт і граничний випадок; години в тестах вигадані.

Не входить: парсинг ДТЕК і невідомі значення годин (етап 3), дві підчерги на адресу (етап 3), порти й сценарій, зокрема перший запуск без стану, форматування (етап 4), серіалізація стану (етап 5).

## Граничні випадки

- Змінився лише `UpdatedAt` → змін немає.
- Після опівночі вчорашнє «завтра» порівнюється з новим «сьогодні»; минулий день, якого немає в новому знімку, — не зміна.
- Дня не було в старому знімку (завтра опубліковано, або сьогодні після нічної паузи) → лише `DayPublished`.
- Дата була в старому `Tomorrow`, а в новому її немає → `DayWithdrawn`: графік переробляється. Коли повернеться — `DayPublished`.
- Зміни в інтервалах, що вже минули, — теж зміни; `Compare` не знає «зараз» і нічого не відсіює.
- Розщеплення: старий інтервал перетинають кілька нових → кожен новий `OutageChanged` з тим самим `Previous`. Злиття — один новий з `Previous` на кілька старих.
- Інтервали не склеюються через опівніч.
- `DaySchedule` не з 24 годин → `ArgumentException`; `IntervalAt` поза [00:00, 24:00) → `ArgumentOutOfRangeException`; межа належить інтервалу, що з неї починається.
- Перехід на літній/зимовий час: ДТЕК дає 24 години, тривалості — за годинником на стіні, тож у день переходу похибка на годину; навмисно.

## Готово, коли

- Усі пункти «Входить» і граничні випадки покриті тестами; `dotnet build` без попереджень, `dotnet test` зелений — локально і в CI.
- Domain без I/O, без читання годинника, без нових пакетів; посилання Core не змінилися.

## Вже зроблено

- Гілка `feature/02-domain-diff`, цей spec.
