# 11. Стиль коду за рев'ю

Складність: низька (механічні правки за точним spec; поведінка не змінюється)

## Мета

Привести `src/` у відповідність із розділом «Style» `.claude/rules/dotnet/code.md` за пунктами «Код» із «Дрібниць» рев'ю від 13.12.2026 (`docs/reviews/2026-12-13-code-review.md`), не змінюючи поведінки.

## Як виконувати

- Виконавець — одна сесія на Sonnet, effort medium, без субагентів.
- Порядок і коміти: `K1`–`K5`, один коміт на пункт; кожен коміт збирається й проходить тести сам.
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
- `C6`. Кількість тестів не змінюється: жоден тест не додається й не видаляється.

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

## Готово, коли

- `K1`–`K5` виконано, по коміту на пункт.
- `dotnet build OutageWatch.slnx -p:TreatWarningsAsErrors=true` без попереджень; `dotnet test --solution OutageWatch.slnx` зелений з тією самою кількістю тестів, що до етапу (виконавець записує обидва числа).
- `git diff main --stat` зачіпає лише файли, названі в `K1`–`K5`, і цей spec.
- Якщо є Docker — офлайн-тести браузера проходять: `docker compose -f compose.test.yaml run --rm --build offline-test`; якщо Docker немає, виконавець пише, що їх пропущено.

## Вже зроблено

- Spec написано.
