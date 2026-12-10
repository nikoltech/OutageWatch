# 2. Domain і диф графіків

Складність: середня

## Мета

Моделі графіка й адресного відключення, склейка годин в інтервали і диф двох знімків: чисті функції в `Core/Domain` з тестами, на які спиратимуться джерело ДТЕК, форматувальники й сценарій.

## Межі

Входить:
- Моделі (`public`, `OutageWatch.Core.Domain`):
  - `QueueId` — назва підчерги як у ДТЕК, формат `^GPV[0-9]+\.[0-9]+\z`; інакше `ArgumentException`.
  - `HourSlot { Yes, No, First, Second }`: `Yes` — `On`, `No` — `Off`, `First` — без світла перші 30 хв години, `Second` — другі; година `1` — 00:00–01:00.
  - `DaySchedule(DateOnly Date, IReadOnlyList<HourSlot> Hours)` — рівно 24 години.
  - `PowerState { On, Off }`; `Interval(TimeSpan Start, TimeSpan End, PowerState State)` з `Duration`; кінець дня — `24:00`.
  - `AddressOutage(string Type, string Reason, DateTime Start, DateTime? End)` — рядки як у ДТЕК, без тлумачення.
  - `Snapshot(QueueId Queue, DaySchedule Today, DaySchedule? Tomorrow, AddressOutage? AddressOutage, DateTime UpdatedAt)`; `Tomorrow == null` — «ще не опублікований»; `Tomorrow.Date` = `Today.Date` + 1 день, інакше `ArgumentException`.
- Час — київський локальний (`DateOnly`, `TimeSpan`, `DateTime`); часових поясів у Domain немає, «зараз» — параметр.
- `DaySchedule.Intervals`: суміжні півгодини з однаковим станом склеєні; інтервали покривають 00:00–24:00 без проміжків.
- `DaySchedule.IntervalAt(TimeSpan time)` — інтервал, що містить момент; «до коли» береться з його `End`, у межах дня (`24:00` — «до кінця дня»).
- `SnapshotDiff.Compare(Snapshot old, Snapshot new)` → `IReadOnlyList<ScheduleChange>`:
  - `ScheduleChange` — абстрактний базовий запис; зміни нижче — похідні `sealed record`.
  - Порядок: за датою; у межах дня спершу `DayPublished` / `DayWithdrawn`, далі зміни інтервалів за початком (`OutageChanged` — за `Current.Start`); `AddressOutageChanged` останнім.
  - Дні зіставляються за датою, а не за позицією «сьогодні/завтра».
  - Порівнюються лише інтервали `Off`; інтервали `On` — їхнє доповнення.
  - Зміни: `DayPublished(Date)`, `DayWithdrawn(Date)`, `OutageAdded(Date, Interval)`, `OutageRemoved(Date, Interval)`, `OutageChanged(Date, Interval Previous, Interval Current)`, `AddressOutageChanged(AddressOutage? Previous, AddressOutage? Current)`.
  - Новий інтервал `Off`, що перетинається зі старими, але має інші межі → `OutageChanged`; `Previous` — проміжок від найранішого початку до найпізнішого кінця перетнутих старих. Без перетину → `OutageAdded` / `OutageRemoved`.
- Тести в `tests/OutageWatch.Tests/Domain/` на кожен пункт і граничний випадок; години, рядки й дати адреси вигадані, підчерга — якої в ДТЕК немає (`GPV9.9`).

Не входить: парсинг ДТЕК і невідомі значення годин (етап 3), дві підчерги на адресу (етап 3), порти й сценарій, зокрема перший запуск без стану і зміна підчерги між запусками, форматування (етап 4), серіалізація стану (етап 5).

## Граничні випадки

- Змінився лише `UpdatedAt` → змін немає.
- Після опівночі вчорашнє «завтра» порівнюється з новим «сьогодні».
- Дня не було в старому знімку (завтра опубліковано, або сьогодні після нічної паузи) → лише `DayPublished`.
- Дата зі старого знімка, якої немає в новому: пізніша за новий `Today.Date` → `DayWithdrawn` (графік переробляється; коли повернеться — `DayPublished`); інакше це минулий день і не зміна.
- Різні `Queue` у знімках → `ArgumentException`.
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
- Domain (моделі, `Intervals`, `IntervalAt`, `SnapshotDiff.Compare`) і тести в `tests/OutageWatch.Tests/Domain/`; `dotnet build` без попереджень, `dotnet test` зелений локально (99 тестів); CI — після пушу.
