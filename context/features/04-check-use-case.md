# 4. Сценарій «перевірити → порівняти → сповістити»

Складність: середня

## Мета

Один запуск: прочитати стан і джерело, вирішити, що надіслати (графік, зміни, поломка, відновлення), надіслати й зберегти стан. Сповіщення і стан — на тимчасових заглушках; джерело розрізняє тимчасові й постійні збої.

## Межі

### Хто що знає

Правило для всього етапу; логіка одного шару не переходить в інший.

| Шар | Знає | Не знає |
|---|---|---|
| Domain | графік і диф; «зараз» — лише параметром | годинник, пороги, збої |
| Application | сценарій, `HealthPolicy`, вид збою (тип `SourceResult`), `Notification` і `CheckState` як дані, моменти часу | рядки кодів збоїв, канали, розмітку, сховище, часовий пояс |
| Infrastructure/Dtek | вид кожного свого збою | пороги, сповіщення |
| Infrastructure/Telegram | текст і розмітку (етап 5) | коли надсилати |
| Infrastructure/State | де і як зберігати (етап 6) | що означає стан |
| Notifier (корінь) | реєстрацію, конфігурацію | логіку |

### Час

- Момент («коли сталося») — `DateTimeOffset` з `TimeProvider.GetUtcNow()`. Інших читань годинника немає: ні `GetLocalNow`, ні `DateTime.Now`, ні `TimeZoneInfo.Local`.
- Графік лишається в часі ДТЕК, як на етапі 3. Пояс — налаштування `Schedule:TimeZone` (`Europe/Kyiv` в `appsettings.json`), не константа; переводять лише адаптери.
- Application часового поясу не знає: `HealthPolicy` рахує різницю моментів, `Notification` несе момент `CheckedAt`.

### Входить

- `SourceResult` (`Core/Application`): новий `Unavailable(string Reason)` — тимчасовий збій; `Failed(string Reason)` — лише постійний. `Blocked` і `ScheduleMissing` — тимчасові.
- ДТЕК, класифікація збоїв однією таблицею в одному файлі `Infrastructure/Dtek` (кожен код оголошений один раз разом з видом). Парсери повертають лише код; `DtekScheduleSource` перетворює його на `Unavailable` / `Failed` за таблицею. Таблиця:

  | Код | Вид | Чому |
  |---|---|---|
  | `browser_failed` | `Unavailable` | мережа, таймаут, Playwright після повторів |
  | `circuit_open` | `Unavailable` | розірваний circuit breaker цього запуску |
  | `rate_limited` | `Unavailable` | вичерпано ліміт звернень цього запуску |
  | `address_unreadable` | `Unavailable` | відповідь за адресою — сторінка помилки, не JSON і не WAF |
  | `address_rejected` | `Unavailable` | `result` хибний: збій ДТЕК або хибна адреса; хибна адреса дасть повідомлення через `AlertAfter` |
  | `house_missing` | `Failed` | будинку немає у відповіді: змінився ключ або хибний `House` |
  | `no_queues` | `Failed` | у будинку нуль підчерг |
  | `queue_invalid` | `Failed` | назва підчерги не в очікуваному форматі |
  | `queue_missing` | `Failed` | підчерги будинку немає у `fact` |
  | `bad_hours` | `Failed` | у дні не 24 години |
  | `bad_hour_value` | `Failed` | невідоме значення години |
  | `today_missing` | `Failed` | у `fact` немає дня `today` |
  | `fact_unreadable` | `Failed` | `fact` не читається |
  | `bad_date` | `Failed` | дата в новому форматі |

- Час:
  - `TimeProvider.System` реєструється один раз, у корені (`NotifierHost`); модулі (`AddDtek`, `AddRunner`) його не реєструють. `TimeProvider` — сервіс рівня хоста, як логування: його реєструє той, хто збирає модулі (застосунок — корінь, тест — сам тест через `FakeTimeProvider`); пропущену реєстрацію ловить `ValidateOnBuild`.
  - Секція `Schedule` (`TimeZone`, обов'язкова): клас Options поруч із `ResilienceOptions`, реєстрація — як `AddResilienceOptions` (безпечна з кожного модуля); на старті перевіряється, що пояс існує. `FactParser` бере пояс звідси замість константи.
  - Заборона читати годинник і пояс машини в обхід `TimeProvider` — у збірці: `Microsoft.CodeAnalysis.BannedApiAnalyzers` (`PrivateAssets="all"`) підключають `src/Directory.Build.props` і `tests/Directory.Build.props`, обидва — один `BannedSymbols.txt` у корені; `spikes/` поза `src` і `tests`, тож заборона на них не діє й перевіряти там нічого. Перелік (кожен рядок з підказкою, що робити замість):

    ```
    P:System.DateTime.Now;Use TimeProvider.GetUtcNow()
    P:System.DateTime.UtcNow;Use TimeProvider.GetUtcNow()
    P:System.DateTime.Today;Use TimeProvider.GetUtcNow()
    P:System.DateTimeOffset.Now;Use TimeProvider.GetUtcNow()
    P:System.DateTimeOffset.UtcNow;Use TimeProvider.GetUtcNow()
    M:System.TimeProvider.GetLocalNow;Convert with Schedule:TimeZone instead
    P:System.TimeZoneInfo.Local;Convert with Schedule:TimeZone instead
    ```
- Порти (`Core/Application`):
  - `IStateStore`: `LoadAsync(ct)` → `CheckState?` (`null` — стану ще немає), `SaveAsync(CheckState, ct)`. Збої — винятки, не результати. Нічого від конкретного сховища (версій, ETag).
  - `CheckState(Snapshot? LastSnapshot, DateTimeOffset? FailingSince, bool Alerted)`; `Alerted` лише разом із `FailingSince`.
  - `INotifier.SendAsync(Notification, ct)` → `bool`: `false` — передбачуваний збій надсилання; непередбачуваний — виняток.
  - `Notification` — дані без розмітки, кожна з `DateTimeOffset CheckedAt`: `CurrentSchedule(Snapshot)`; `ScheduleChanged(Snapshot Current, IReadOnlyList<ScheduleChange> Changes)`; `QueuesChanged(IReadOnlyList<QueueId> Previous, IReadOnlyList<QueueId> Current)`; `SourceUnavailable(SourceResult Failure, DateTimeOffset Since)` (`Failure` — будь-який результат, крім `Ok`); `SourceRecovered(DateTimeOffset Since)`.
  - `IMessageFormatter` — не порт Application: це внутрішня частина адаптерів каналів (етап 5).
- `HealthOptions` (`Core/Application`, секція `Health`): `AlertAfter`, у `appsettings.json` 30 хв, на старті — більше нуля. `HealthPolicy` отримує `IOptions<HealthOptions>`; `AddCore(config)` прив'язує секцію з валідацією на старті (Core отримує `Microsoft.Extensions.Options.ConfigurationExtensions`).
- `HealthPolicy` — чисте рішення без I/O: (`FailingSince`, `Alerted`, результат, зараз) → (новий `FailingSince`, `Alerted`, повідомлення або нічого):

  | Результат | Було | Стає | Повідомлення |
  |---|---|---|---|
  | `Ok` | `Alerted` | `null`, `false` | `SourceRecovered(Since = FailingSince)` |
  | `Ok` | не `Alerted` | `null`, `false` | — |
  | не `Ok` | `Alerted` | без змін | — |
  | `Failed` | не `Alerted` | `FailingSince ?? зараз`, `true` | `SourceUnavailable` |
  | `Blocked`, `ScheduleMissing`, `Unavailable` | не `Alerted`, `зараз − (FailingSince ?? зараз) ≥ AlertAfter` | `FailingSince ?? зараз`, `true` | `SourceUnavailable` |
  | `Blocked`, `ScheduleMissing`, `Unavailable` | не `Alerted`, менше `AlertAfter` | `FailingSince ?? зараз`, `false` | — |

- `CheckScheduleUseCase`, один запуск:
  1. `зараз` = `GetUtcNow()`; прочитати стан; прочитати джерело.
  2. `HealthPolicy`; її повідомлення йде першим.
  3. Лише при `Ok`: стану зі знімком немає → `CurrentSchedule`; інакше `SnapshotDiff.Compare(старий, новий)`: є `QueueAdded` / `QueueRemoved` → `QueuesChanged` (підчерги старого й нового знімка); є будь-які зміни → `ScheduleChanged` з усіма змінами, зокрема минулими. Новий знімок іде в стан лише при першому знімку або непорожньому дифі.
  4. Надіслати повідомлення по черзі; перше `false` → Warning з видом повідомлення, решту не надсилати, стан не зберігати, завершити.
  5. Зберегти стан, лише якщо він змінився. Зміну визначати явно (перший знімок, непорожній диф, інші `FailingSince` / `Alerted`), не порівнянням записів: `Snapshot` містить списки, а рівність записів порівнює їх за посиланням.
  - Лог: вид результату джерела з кодом `Reason`, види надісланих повідомлень; без підчерг, графіка й адреси.
- Тимчасові заглушки до етапів 5 і 6 (застосунок має запускатися):
  - `Infrastructure/Telegram`: `INotifier` пише в лог лише вид повідомлення й повертає `true`; реєструє `AddTelegram`.
  - `Infrastructure/State`: `IStateStore` у пам'яті процесу; реєструє `AddState`.
- `DtekScheduleSource`: прибрати невикористані константи `PageTimeout` і `FactTimeout` (значення беруться з Options).
- Контекст: `architecture.md` (порти, `SourceResult`, контракт часу), `Application/AGENTS.md` (порти; `INotifier` надсилає `Notification` — дані без розмітки — і повертає `bool`; `HealthPolicy` замість «лічильника збоїв»), `configuration.md` (секції `Health`, `Schedule`, види збоїв у «Поломки»), `Dtek/AGENTS.md` (вказівник на таблицю збоїв), `State/AGENTS.md` (стан — `CheckState`, не лічильник), `Telegram/AGENTS.md` (`INotifier` отримує `Notification` як дані й форматує сам); кандидат в ADR у `architecture.md`: час лише через `TimeProvider`, заборона в збірці. Виконавець `.claude/rules/` не змінює: правила спільні для проєктів.
- Тести:
  - `HealthPolicy` — кожен рядок таблиці й межа `AlertAfter` (рівно / на мить менше);
  - сценарій на підробках портів і `FakeTimeProvider` — кожен граничний випадок нижче;
  - класифікація — вид кожного коду з таблиці;
  - `Schedule:TimeZone` — неіснуючий пояс не проходить валідацію; `FactParser` — на справжньому `Europe/Kyiv`, тести етапу 3 зелені;
  - хост збирається і видає `ICheckSchedule` з усіма портами; тест captive dependencies зелений.

### Не входить

Текст, розмітка й кнопки повідомлень, `IMessageFormatter`, `Telegram:Enabled` (етап 5); справжнє сховище, вибір `State:Store`, файлове сховище в Docker volume (етап 6); workflow, `BlockedPause`, heartbeat (етап 7); зміни Domain; нагадування про довгий збій; тихі години; `Dockerfile` — шар restore переробляє `chore/dockerfile-restore` (файли restore, зокрема `Directory.Build.props`, підхоплює за шаблоном).

## Граничні випадки

- Перший запуск, джерело не `Ok` → лише `HealthPolicy`; `LastSnapshot` лишається `null`.
- Змінився лише `UpdatedAt` → нічого не надсилати й не зберігати.
- `Ok` після повідомлення про поломку зі змінами → `SourceRecovered`, далі `QueuesChanged` (якщо є), `ScheduleChanged`; стан — після всіх.
- Збій надсилання будь-якого повідомлення → решта не надсилається, стан не зберігається, код 0; наступний запуск повторює все (дубль уже надісланих допустимий).
- Тимчасовий збій переходить у `Failed` до повідомлення → повідомлення одразу, `Since` — початок першого збою.
- Після повідомлення збій змінює вид → нового повідомлення немає.
- Збій о 22:55 триває на першому ранковому запуску → повідомлення одразу (перерва нічних запусків рахується як тривалість).
- Збережений знімок кількаденної давнини → звичайний диф; минулі дні — не зміна (інваріант C2 етапу 2).
- `IStateStore` кидає виняток при читанні чи записі → виняток іде нагору (код 1, червоний запуск); після надісланого повідомлення наступний запуск надішле його ще раз.
- Таймаут запуску (`CheckRunner`) посеред сценарію → стан не зберігається.

## Готово, коли

- Усі пункти «Входить» і граничні випадки покриті тестами; `dotnet build` без попереджень, `dotnet test` зелений — локально і в CI; офлайн-тести браузера зелені.
- `docker compose run --rm --build notifier` з `.env` завершується з кодом 0; у лозі — вид результату й `CurrentSchedule`, без підчерг, графіка й адреси.
- Збірка `src` і `tests` без `RS0030`; виклик будь-якого API з `BannedSymbols.txt` дає помилку збірки (перевірити один раз вручну й прибрати).
- В описі PR — таблиця «код → вид → чому» для звірки з файлом класифікації.

## Вже зроблено

- Заборона API: `BannedSymbols.txt`, `src/` і `tests/Directory.Build.props`, `RS0030` — помилка збірки; перевірено вручну в `src` і `tests` (виклик `DateTime.Now` / `TimeZoneInfo.Local`), проби прибрано.
- Час: секція `Schedule` з валідацією, `TimeProvider` реєструє `NotifierHost`, `FactParser` і `SnapshotParser` отримують пояс параметром.
- Збої джерела: `SourceResult.Unavailable`, таблиця `DtekFailure` (коди як константи, вид — один словник), невикористані константи з `DtekScheduleSource` прибрано.
- Порти й дані: `IStateStore`, `INotifier`, `CheckState` (`Alerted` лише з `FailingSince` — перевіряє конструктор), `Notification` (`CheckedAt` — абстрактна властивість бази).
- `HealthOptions` / `HealthPolicy`, `AddCore(config)`; `CheckScheduleUseCase`; заглушки `LogNotifier` (`AddTelegram`) і `InMemoryStateStore` (`AddState`).
- Тести: 228 у `dotnet test` (6 пропущено — `Explicit` браузерні), офлайн-браузерні в Docker зелені (5).
- Перевірено: `dotnet build` без попереджень; `docker compose run --rm --build notifier` → код 0, лог містить лише `Source result: Ok` і `CurrentSchedule`.
- Контекст оновлено: `architecture.md`, `configuration.md`, `Application`, `Dtek`, `State`, `Telegram` `AGENTS.md`.
- Понад spec (на вимогу власника): `Dtek:Url` у Options замість константи; теки `Dtek/Parsing`, `Dtek/Browser`, `Resilience`; `ScheduleOptions` у `Dtek/` (єдиний споживач), `AddResilienceOptions` у `Resilience/`; `AdapterResilience` → `ResiliencePipelineBuilderExtensions`; `Notification` з `CheckedAt` у конструкторі бази.
- Не зроблено: таблиця «код → вид → чому» в описі PR (відкриваєш ти; джерело — `DtekFailure.cs` і spec).
