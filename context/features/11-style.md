# 11. Стиль коду за рев'ю

Складність: середня (`K1`–`K5` механічні, `K6` — код за чітким spec; поведінка застосунку не змінюється)

## Мета

Привести `src/` у відповідність із розділом «Style» `.claude/rules/dotnet/code.md` за пунктами «Код» із «Дрібниць» рев'ю від 13.12.2026 (`docs/reviews/2026-12-13-code-review.md`) і прибрати спільні реєстрації опцій: параметри запобіжників — в опціях кожного модуля, часовий пояс — константа (`K6`), не змінюючи поведінки застосунку.

## Як виконувати

- Виконавець — одна сесія на Sonnet, effort medium, без субагентів.
- Порядок і коміти: `K1`–`K6`, один коміт на пункт; кожен коміт збирається й проходить тести сам.
- Правити лише рядки, названі в пункті; решту файлу не форматувати.
- Якщо правка не збирається або падає тест за 2–3 спроби — зупинитися й написати власникові.

## Межі

Шлях `Notifier/` нижче — `src/OutageWatch.Notifier/`, `Core/` — `src/OutageWatch.Core/`.

### Входить

**K1. Іменовані літеральні аргументи.** Іменуються лише аргументи-літерали `true`, `false`, `null`, `""`; решта аргументів лишається позиційною на своїх місцях.

- `Core/Application/CheckScheduleUseCase.cs`, `RunAsync`: `?? new CheckState(LastSnapshot: null, FailingSince: null, Alerted: false);`
- `Core/Application/HealthPolicy.cs`, метод `Decide`:
  - `return new(FailingSince: null, Alerted: false, alerted ? new Notification.SourceRecovered(failingSince!.Value, now) : null);`
  - `return new(failingSince, Alerted: true, Notification: null);`
  - `? new(since, Alerted: true, new Notification.SourceUnavailable(result, since, now))`
  - `: new(since, Alerted: false, Notification: null);`
- `Notifier/Infrastructure/Dtek/ScheduleSource.cs`, `ReadPageAsync`:
  - `return new RawPage(await page.ContentAsync(), FactJson: null, AddressBody: "");`
  - `return new RawPage(Html: "", fact, await FetchAddressAsync(page, options.Value.AddressForm!));`
- `Notifier/Infrastructure/State/GitHub/GitHubVariableStateStore.cs`:
  - `LoadAsync`: `await SendAsync(HttpMethod.Get, $"{_variablesPath}/{_variable}", body: null, ct);`
  - `Rejected`: `new($"GitHub answered the state request with status {(int)status}.", inner: null, status);`

**K2. Публічні члени перед приватними.** `Notifier/Infrastructure/Messengers/MessageText/ChangeSummary.cs`: `Span` і `QueueOf` переносяться без змін одразу після `Lines`, у цьому порядку; приватні методи лишаються після них у поточному порядку.

**K3. Ланцюжки з трьох і більше викликів — по виклику на рядок.**

- `Core/Domain/Snapshot.cs`, `Validated`: умова повтору підчерги — `if (queues.DistinctBy(queue => queue.Queue).Count() != queues.Count)` (два виклики, той самий результат: `QueueId` — record).
- `Notifier/Infrastructure/Messengers/MessageText/ChangeSummary.cs`, `Outages`:

  ```csharp
  var outages = day?.Intervals
      .Where(interval => interval.State == PowerState.Off)
      .Select(Span)
      .ToArray() ?? [];
  ```

- `Notifier/Infrastructure/Messengers/Telegram/TelegramFormatter.cs`, `Format(TextSpan)`:

  ```csharp
  var escaped = span.Text
      .Replace("&", "&amp;")
      .Replace("<", "&lt;")
      .Replace(">", "&gt;");
  ```

**K4. Сигнатури за довжиною.** Межа — 120 символів разом з відступом, без тіла виразу. Довші — по параметру на рядок, як сусідні сигнатури того самого файлу (усі параметри з нового рядка, `)` після останнього):

- `Core/Application/CheckState.cs`: оголошення `CheckState` — як записи в `Notification.cs`:

  ```csharp
  public sealed record CheckState(
      Snapshot? LastSnapshot,
      DateTimeOffset? FailingSince,
      bool Alerted,
      DateTimeOffset? BlockedAt = null)
  ```

- `Core/Domain/SnapshotDiff.cs`: `OutageChanges(QueueId queue, DateOnly date, DaySchedule previous, DaySchedule current)` — як `DayChanges` у тому ж файлі.
- `Notifier/Infrastructure/Messengers/MessageText/ScheduleText.cs`: `Build(Snapshot snapshot, IReadOnlyList<ScheduleChange> changes, Moment moment, bool withChangeList)` і `IntervalLine(Interval interval, DateOnly date, IReadOnlyList<ScheduleChange> changes, Moment moment)` — як `Changed` і `QueueLines` у тому ж файлі.

Коротша, але розбита — в один рядок: `Notifier/Infrastructure/DependencyInjection.cs`:

```csharp
public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config) =>
    services
        .AddDtek(config)
        .AddMessengers(config)
        .AddState(config);
```

**K5. Ім'я `HttpClient` Telegram за операцією.** `Notifier/Infrastructure/Messengers/Telegram/TelegramNotifier.cs`: `HttpClientName = "telegram-send"` (як `PipelineName`; у `GitHubVariableStateStore` обидва імені теж однакові). Логери цього клієнта вимкнені (`RemoveAllLoggers`), тести беруть ім'я з константи — нічого більше не змінюється.

**K6. Параметри запобіжників — у опціях кожного модуля; часовий пояс — константа.** Не стиль, а зміна конфігурації й реєстрації DI (рішення власника). Зараз одна секція `Resilience` спільна для всіх адаптерів, а `AddAdapterPipeline` реєструє її при кожному виклику (тричі: `Configure` додається тричі). Параметри запобіжників різних сервісів різні за природою й мають змінюватися окремо; модулі не залежать один від одного й не бачать чужих параметрів. Перша реалізація K6 (`84a1757`, ідемпотентний `AddValidatedOptions`) скасовується в цьому ж коміті: файл `tests/OutageWatch.Tests/Configuration/OptionsServiceCollectionExtensionsTests.cs` видаляється, `OptionsServiceCollectionExtensions.cs` повертається до стану перед `84a1757`.

- Конфігурація (`Notifier/appsettings.json`): секції `Resilience` верхнього рівня немає; підсекція `Resilience` — у `Dtek`, `Telegram` і `State:GitHub`, у кожній ті самі значення, що зараз (`Attempts` 3, `RetryDelay` 00:00:02, `AttemptTimeout` 00:00:30, `BreakerFailures` 3, `MaxRequestsPerRun` 10). Поведінка не змінюється, значення налаштовуються окремо пізніше.
- `ResilienceOptions` — без `SectionName`; властивість `public ResilienceOptions Resilience { get; set; } = new();` у `DtekOptions`, `TelegramOptions`, `GitHubStateOptions`.
- `ResilienceOptionsValidator` (зараз `IValidateOptions<ResilienceOptions>` з префіксом `Resilience:`) стає `internal static class ResilienceValidation` з методом `IEnumerable<string> Failures(ResilienceOptions options, string sectionPath)`: ті самі умови, повідомлення `"{sectionPath}:{setting} must be {requirement}"`; через `AddValidatedOptions` більше не реєструється. Валідатори модулів додають ці помилки: `DtekOptionsValidator` — для `Dtek:Resilience`, `GitHubStateOptionsValidator` — для `State:GitHub:Resilience`, `TelegramOptionsValidator` — для `Telegram:Resilience` лише коли Telegram увімкнено (як решта його налаштувань).
- `DtekOptionsValidator` — без залежності `IOptions<ResilienceOptions>`: `PageTimeout` і `FactTimeout` порівнюються з `options.Resilience.AttemptTimeout`, у повідомленні — `Dtek:Resilience:AttemptTimeout`.
- `Notifier/Infrastructure/Resilience/DependencyInjection.cs`: опцій не реєструє; сигнатура

  ```csharp
  public static IServiceCollection AddAdapterPipeline<TOptions>(this IServiceCollection services,
      string name,
      Func<TOptions, ResilienceOptions> resilienceOf,
      Func<Exception, ResilienceOptions, bool> shouldRetry,
      Func<Exception, TimeSpan?>? retryAfter = null)
      where TOptions : class
  ```

  у фабриці конвеєра — `var options = resilienceOf(context.ServiceProvider.GetRequiredService<IOptions<TOptions>>().Value);`, решта як зараз. Виклики: `AddAdapterPipeline<DtekOptions>(ScheduleSource.PipelineName, options => options.Resilience, …)`, так само для `TelegramOptions` і `GitHubStateOptions`; модуль реєструє лише власні опції. XML-коментар над методом: «AddAdapterPipeline registers the named pipeline of one adapter operation with the resilience parameters taken from its module's options.» `AddTelegramNotifier` після цього не читає конфігурацію — параметр `config` зникає, виклик у `AddMessengers` оновлюється.
- Часовий пояс — не налаштування: застосунок для одного графіка, пояс завжди `Europe/Kyiv` (рішення власника). Новий `Core/Domain/ScheduleTime.cs`: `public static class ScheduleTime` з `public const string ZoneId = "Europe/Kyiv";` і docstring «ScheduleTime holds the time zone every schedule and its "now" are read in.». `ScheduleOptions.cs`, папка `Notifier/Infrastructure/Schedule/`, секція `Schedule` в `appsettings.json` і обидві реєстрації `ScheduleOptions` (`Dtek/DependencyInjection.cs`, `Messengers/Telegram/DependencyInjection.cs`) зникають; `ScheduleSource` і `TelegramNotifier` — без `IOptions<ScheduleOptions>`, пояс — `TimeZoneInfo.FindSystemTimeZoneById(ScheduleTime.ZoneId)`: знання про пояс — лише константа в `Core`, переводять час лише адаптери (`architecture.md`). Пояс у робочому образі є: валідатор `ScheduleOptions` перевіряв `Europe/Kyiv` на кожному старті в Actions; офлайн-тести в Docker (нижче) перевіряють це й після `K6`. `BannedSymbols.txt`: повідомлення `GetLocalNow` і `TimeZoneInfo.Local` — «Convert with ScheduleTime.ZoneId instead». `Core/Domain/AGENTS.md` — рядок: `ScheduleTime.ZoneId` — пояс графіка й «зараз»; переводять адаптери. `context/architecture.md`, рядок «Час»: `Schedule:TimeZone` → `ScheduleTime.ZoneId`.
- Документи: `context/configuration.md` — рядок «Стійкість» (підсекція `Resilience` у кожному адаптері, ті самі значення за замовчуванням, змінюються окремо) і посилання `Resilience:AttemptTimeout` у рядках ДТЕК і Telegram → `Dtek:Resilience:AttemptTimeout`, `Telegram:Resilience:AttemptTimeout`. Згадки секції `Schedule` / `ScheduleOptions` — у `context/configuration.md`, `context/architecture.md` (дерево без `Schedule/`), `context/message-format.md`, `Notifier/Infrastructure/Dtek/AGENTS.md` — на `ScheduleTime.ZoneId`.
- Тести: аргументи `--Resilience:X` → `--Dtek:Resilience:X`, `--Telegram:Resilience:X`, `--State:GitHub:Resilience:X` за модулем тесту; `NotifierHostTests` — значення за замовчуванням і помилки валідації читаються з опцій кожного модуля, назви помилок — з повним шляхом; `DtekOptionsTests` — валідатор без `Options.Create(…)`. Нові тести в `NotifierHostTests` (один `[Theory]`, два випадки) з увімкненими модулями (`Telegram:Enabled=true` з токеном і чатом; `State:Enabled=true` з PAT, ключем і репозиторієм — вигадані значення, як у сусідніх тестах): `--Telegram:Resilience:Attempts=1` і `--State:GitHub:Resilience:Attempts=1` змінюють `Resilience.Attempts` свого модуля на 1 і не змінюють `DtekOptions.Resilience.Attempts` (3). Тести, що задають чи перевіряють `Schedule:TimeZone` / `ScheduleOptions` (`NotifierHostTests`, `ScheduleSourceTests`), — на `ScheduleTime.ZoneId` або видаляються, якщо перевіряли лише валідацію поясу; новий тест: `FindSystemTimeZoneById(ScheduleTime.ZoneId)` не кидає.

### Не входить

- Інші групи «Дрібниць»: коментарі й docstrings (зокрема `#pragma CA1873` у `Program.cs`), слабкі й відсутні тести, збірка й CI — рішення власника; `DaySchedule.Hours` без копії — не стиль.
- Тести (`tests/`): стиль там не правиться — неіменовані `true`/`false`/`null` у конструкторах `CheckState`, `HealthDecision`, `AddressOutageChanged` та інше лишаються.
- Перейменування типів, що повторюють назву папки (`Telegram/TelegramNotifier`, `TelegramOptions`, `TelegramFormatter`, `WhatsApp/WhatsAppFormatter`, `GitHub/GitHubStateOptions`, `Dtek/DtekOptions`, `Dtek/DtekFailure`, `State/StateCodec`, `MessageText/MessageTextBuilder`…): коротка назва неоднозначна там, де її вживають (`Options` — клас `Microsoft.Extensions.Options`, `Notifier` — простір імен `OutageWatch.Notifier`, `TelegramNotifier` вживає обидва `…Formatter`, `Failure` — і `Parsed<T>.Failure`), а перейменування змінює категорії логів (`ILogger<T>`) і тягне правки в `context/` і тести — правило дозволяє лишити.
- Довгі рядки, що не є сигнатурами (рядки інтерполяції, вирази, `throw`): правило обмежує лише сигнатури.
- Розбиті сигнатури понад 120 символів, де перший параметр — суб'єкт (`AddressParser.TryParseQueues`, `TryParseOutage` тощо): розташування параметрів не змінюється.
- `new ResiliencePipelineBuilder().AddAdapterResilience(…).Build()` у тестах; виклики, вкладені в аргументи (`StateCodecs.Create().Decode(body.GetProperty(…).GetString()!)`), — не ланцюжок із трьох.

## Інваріанти

- `C1`. `HealthPolicy.Decide` повертає ті самі `HealthDecision` для всіх входів.
- `C2`. `Snapshot` з повтореною підчергою — той самий `ArgumentException` («A snapshot must not repeat a queue.»); без повтору — без винятку.
- `C3`. Екранування HTML у Telegram: `&` замінюється першим, тож `&lt;` не стає `&amp;lt;`; результат той самий.
- `C4`. Текст «Що змінилося» й `RawPage` для сторінки без графіка — ті самі.
- `C5`. Telegram-клієнт без логерів; запит GitHub `GET` без тіла; `HttpRequestException` від `Rejected` — без внутрішнього винятку, зі статусом.
- `C6`. Жоден тест, що був до етапу, не видаляється; три тести першої реалізації `K6` зникають разом із нею; додаються тести `K6`: незалежність параметрів (2 випадки) і пояс `ScheduleTime`; тести, що перевіряли лише валідацію `ScheduleOptions`, зникають разом із ним.
- `C7`. Кожен тип опцій реєструється один раз, власним модулем; часовий пояс — `Europe/Kyiv` для графіка й для «зараз»; запобіжники кожного адаптера мають ті самі значення, що до етапу; валідація й повідомлення про нерозібране значення — під час `NotifierHost.Build`, з повним шляхом налаштування.

## Навмисні дивацтва — не виправляти

- `Q1`. `HttpClientName` і `PipelineName` однакові — у Telegram і в GitHub: один клієнт на одну операцію.

## Перевірка

| Пункт | Тести (`tests/OutageWatch.Tests/`) |
|---|---|
| `C1` | `Application/HealthPolicyTests`, `Application/CheckScheduleUseCaseTests` |
| `C2` | `Domain/SnapshotTests` |
| `C3` | `Infrastructure/Messengers/Telegram/TelegramFormatterTests` |
| `C4` | `Infrastructure/Messengers/MessageText/MessageTextBuilderScheduleTests`, `Infrastructure/Dtek/Parsing/SnapshotParserTests`, `Infrastructure/Dtek/ScheduleSourceOfflineTests` (Docker) |
| `C5` | `Infrastructure/Messengers/Telegram/TelegramNotifierTests`, `Infrastructure/State/GitHub/GitHubVariableStateStoreTests` |
| `C6` | вивід `dotnet test` |
| `C7` | `Hosting/NotifierHostTests`, `*OptionsTests`, тести адаптерів з `--…:Resilience:…` |

## Готово, коли

- `K1`–`K6` виконано, по коміту на пункт.
- `dotnet build OutageWatch.slnx -p:TreatWarningsAsErrors=true` без попереджень; `dotnet test --solution OutageWatch.slnx` зелений; кількість тестів порівнюється з 435 на `main` до етапу: різниця — лише тести, названі в `K6`; виконавець записує обидва числа й перелік доданих і видалених тестів (для `[Theory]` — число випадків).
- `git diff main --stat` зачіпає лише файли, названі в `K1`–`K6` (зокрема тести, `appsettings.json`, `BannedSymbols.txt` і документи `K6`), цей spec, `.claude/rules/dotnet/code.md` і `.claude/agents/reviewer.md` (правила, погоджені власником у цьому етапі).
- Офлайн-тести браузера в Docker проходять: `docker compose -f compose.test.yaml run --rm --build offline-test` (обов'язково: перевіряють пояс у робочому образі).

## Вже зроблено

- Spec написано.
- `K1`–`K5` виконано, по коміту на пункт; збірка з `TreatWarningsAsErrors` без попереджень.
- Перша реалізація `K6` (`84a1757`, ідемпотентний `AddValidatedOptions`) відкинута за рев'ю: перевіряла повтор неповно; `K6` переписано — параметри запобіжників у опціях модулів.
- `K6` виконано одним комітом поверх `84a1757` (він скасований у ньому): параметри запобіжників у `Dtek`, `Telegram`, `State:GitHub`; `ScheduleTime.ZoneId` замість `Schedule`.
- Тестів: на `main` 435, після етапу 438: видалено `Build_NothingConfigured_ReadsKyivScheduleZone` (1) і `Build_ScheduleZoneInvalid_ReportsSetting` (2 випадки); додано `ZoneId_KyivScheduleZone_ExistsInTheSystem` (1), `Build_ModuleResilienceOverridden_ChangesOnlyThatModule` (2 випадки), `Build_ModuleResilienceInvalid_ReportsFullPath` (2 випадки) і `Build_TelegramDisabledWithInvalidResilience_Builds` (1). Решта правок тестів — лише аргументи й конструктори. 8 пропущених — як і до етапу (Docker, live).
- Офлайн-тести браузера в Docker: 5 з 5 пройдено.
