# 10. Спрощення за рев'ю коду

Складність: середня (код за чітким spec; поведінка не змінюється)

## Мета

Прибрати дублювання, знайдене рев'ю від 13.12.2026 (`docs/reviews/2026-12-13-code-review.md`, розділ «Спрощення», пункти `S1`–`S7`), не змінюючи поведінки: ті самі запобіжники, валідація, логи й коди збоїв.

## Як виконувати

- Виконавець — одна сесія на Sonnet, effort medium, без субагентів.
- Порядок і коміти: `S2`, `S1`, `S3`, `S4`, `S5`, `S6`, `S7` — один коміт на пункт; кожен коміт збирається й проходить тести сам (`S1` використовує помічник із `S2`).
- Невикористані `using` після змін — прибрати.
- Якщо пункт не вдається виконати без зміни поведінки (падає тест з «Перевірки») за 2–3 спроби — зупинитися й написати власникові.

## Межі

Шлях `Notifier/` нижче — `src/OutageWatch.Notifier/`.

### Входить

**S2. Опції з валідатором — один виклик.**

- `Notifier/Configuration/OptionsServiceCollectionExtensions.cs`: `AddValidatedOptions<T>` замінити на `AddValidatedOptions<TOptions, TValidator>(this IServiceCollection services, IConfiguration config, string sectionName)`, `where TOptions : class where TValidator : class, IValidateOptions<TOptions>`; повертає `OptionsBuilder<TOptions>`, як досі. Тіло — як зараз (прив'язка з перехопленням `InvalidOperationException`, `ValidateOnStart`) плюс `services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TOptions>, TValidator>())`. Перегрузки з одним параметром типу не лишається.
- Усі виклики переходять на нову форму, окремі рядки реєстрації валідатора зникають: `Runner/DependencyInjection.cs` (`RunOptions`), `Infrastructure/Dtek/DependencyInjection.cs` (`DtekOptions`), `Infrastructure/Messengers/DependencyInjection.cs` (`TelegramOptions`), `Infrastructure/State/DependencyInjection.cs` (`StateOptions`, `GitHubStateOptions`), `Infrastructure/Resilience/DependencyInjection.cs` (`ResilienceOptions`).
- `Infrastructure/Schedule/DependencyInjection.cs` видалити; `Dtek/DependencyInjection.cs` і `Messengers/Telegram/DependencyInjection.cs` замість `AddScheduleOptions(config)` викликають `AddValidatedOptions<ScheduleOptions, ScheduleOptionsValidator>(config, ScheduleOptions.SectionName)`. Папка `Schedule/` із `ScheduleOptions.cs` лишається.

**S1. Конвеєр запобіжників реєструє один помічник.**

- `Notifier/Infrastructure/Resilience/DependencyInjection.cs`: замість `AddResilienceOptions` — публічний

  ```csharp
  public static IServiceCollection AddAdapterPipeline(this IServiceCollection services,
      IConfiguration config,
      string name,
      Func<Exception, ResilienceOptions, bool> shouldRetry,
      Func<Exception, TimeSpan?>? retryAfter = null)
  ```

  Він реєструє `ResilienceOptions` (`AddValidatedOptions<ResilienceOptions, ResilienceOptionsValidator>`) і `AddResiliencePipeline(name, …)`, у якому бере `IOptions<ResilienceOptions>` і `TimeProvider` з `context.ServiceProvider`, викликає `builder.AddAdapterResilience(options, time, ex => shouldRetry(ex, options), retryAfter)` і ставить `builder.TelemetryListener = null` з одним коментарем: `// the telemetry would log attempt results and exception messages, which may quote the address or a request URL with the token`. Docstring — одне речення: помічник реєструє іменований конвеєр однієї операції адаптера разом зі спільними опціями `Resilience`, які той читає.
- Виклики:
  - `Dtek/DependencyInjection.cs`: `AddAdapterPipeline(config, ScheduleSource.PipelineName, (ex, _) => ScheduleSource.IsTransient(ex))`; інлайн-конвеєр і `AddResilienceOptions` зникають.
  - `Messengers/Telegram/DependencyInjection.cs`: `AddAdapterPipeline(config, TelegramNotifier.PipelineName, (ex, options) => TelegramNotifier.IsRetryable(ex, options.AttemptTimeout), TelegramNotifier.RetryAfterOf)`.
  - `State/DependencyInjection.cs`: `AddAdapterPipeline(config, GitHubVariableStateStore.PipelineName, (ex, _) => GitHubVariableStateStore.IsRetryable(ex))`.
- `TelegramNotifier.ConfigurePipeline` і `GitHubVariableStateStore.ConfigurePipeline` видалити разом із їхніми коментарями про телеметрію; `TelegramNotifier.IsRetryable`, `TelegramNotifier.RetryAfterOf`, `GitHubVariableStateStore.IsRetryable` стають `public static` і стоять серед публічних членів (перед приватними). Їхні тіла не змінюються.
- `ResiliencePipelineBuilderExtensions.AddAdapterResilience` не змінюється (його прямо викликають `ResiliencePipelineBuilderExtensionsTests` і `ScheduleSourceTests`).

**S3. Попередження «стан не читається» — в одному місці.** Зараз попередження за один запуск пишеться один раз, але рядок логу є і в кодеку, і в сховищі; лишається лише в сховищі.

- `Notifier/Infrastructure/State/StateCodec.cs`: без `ILogger<StateCodec>`; `Decode` — це колишній `TryRead` (повертає `null`, коли значення не читається, без логу), `TryRead` зникає. Docstring `Decode`: `Decode returns the stored state, or null when the value cannot be read.`
- `State/GitHub/GitHubVariableStateStore.cs`, приватний `Decode`: стан — `codec.Decode(variable.Value)`, якщо JSON розібрано й `variable` не null, інакше `null`; якщо підсумок `null` — один `logger.LogWarning("State: the stored value cannot be read")`. Текст попередження не змінюється.
- Тести: `tests/OutageWatch.Tests/TestSupport/StateCodecs.cs` — `Create(string? key = null)` без логера. `Infrastructure/State/StateCodecTests.cs` — поле `_logs` зникає; `Decode_ValueNotEncrypted_ReturnsNullAndWarns` → `Decode_ValueNotEncrypted_ReturnsNull`, `Decode_ValueOfAnotherKey_ReturnsNullAndWarns` → `Decode_ValueOfAnotherKey_ReturnsNull`, `Decode_PlaintextNotAState_ReturnsNullAndWarnsWithoutTheValue` → `Decode_PlaintextNotAState_ReturnsNull` (лише `Assert.Null`); `Decode_ReadableValue_DoesNotWarn` видалити; приватний помічник `Decode` у тестах — `StateCodecs.Create().Decode(value)`.

**S4. `DtekFailure` без словника й enum.**

- `Notifier/Infrastructure/Dtek/DtekFailure.cs`: константи кодів лишаються; словник `Kinds` і enum `FailureKind` замінює `private static readonly HashSet<string> Temporary = [BrowserFailed, CircuitOpen, RateLimited, AddressUnreadable, AddressRejected];` а `ToResult(code) => Temporary.Contains(code) ? new SourceResult.Unavailable(code) : new SourceResult.Failed(code)`. Рядок `<exception cref="KeyNotFoundException">` зникає. Docstring класу: `DtekFailure declares every failure code of the adapter and lists the temporary ones; any other code is permanent.`
- `tests/.../Infrastructure/Dtek/DtekFailureTests.cs`: `ToResult_UndeclaredCode_Throws` → `ToResult_UndeclaredCode_ReturnsFailed` (`"made_up"` → `Failed("made_up")`).
- `Notifier/Infrastructure/Dtek/AGENTS.md`: рядок «Failure codes … live in one table: `DtekFailure.cs`; …» → «Failure codes are declared in `DtekFailure.cs`, which lists the temporary (`Unavailable`) ones; any other code is permanent (`Failed`). Parsers return the code and, for `bad_date`, the rejected date string.»
- `context/configuration.md`, рядок «Поломки»: «решта кодів таблиці в …» → «решта кодів, оголошених у `Infrastructure/Dtek/DtekFailure.cs`».

**S5. `CheckRunner.RunAsync` без токена.**

- `Notifier/Runner/CheckRunner.cs`: `RunAsync()` без параметрів; зв'язаний `CancellationTokenSource` зникає, `check.RunAsync(deadline.Token)`, `catch (OperationCanceledException) when (deadline.IsCancellationRequested)`. `Program.cs` не змінюється.
- `tests/.../Runner/CheckRunnerTests.cs`: `RunAsync_CallerCancels_PropagatesCancellation` видалити; решта викликає `runner.RunAsync()`; локальна `ct` у `RunAsync_CheckFails_PropagatesFailure` зникає.

**S6. Docstrings, що повторюють назву.** Видалити лише ці рядки:

- `src/OutageWatch.Core/Application/Notification.cs`: `<param name="CheckedAt">…`;
- `Notifier/Infrastructure/State/GitHub/GitHubStateOptions.cs`: `<summary>` над `Variable`.

Коментар про телеметрію в `GitHubVariableStateStore` зникає в `S1`. Решту docstrings у файлах із рев'ю (`CheckState`, `SourceResult`, `ResilienceOptions`, клас `GitHubVariableStateStore`) не чіпати: вони містять контракт, якого назва не каже (null-семантика, «сторінка прийшла без графіка», «на адаптер і з повторами», «зашифровано»).

**S7. Один `IsEnabled`.**

- Новий `Notifier/Configuration/EnabledFlag.cs` (не `ConfigurationExtensions`: так зветься клас `Microsoft.Extensions.Configuration`):

  ```csharp
  internal static class EnabledFlag
  {
      private const string EnabledKey = "Enabled";

      // an unparsable flag is reported by the options validation; here it only means "off"
      public static bool IsEnabled(this IConfiguration config, string sectionName) =>
          bool.TryParse(config[$"{sectionName}:{EnabledKey}"], out var enabled) && enabled;
  }
  ```

- `Messengers/DependencyInjection.cs`: `if (config.IsEnabled(TelegramOptions.SectionName)) return services.AddTelegramNotifier(config);`; `State/DependencyInjection.cs`: `if (!config.IsEnabled(StateOptions.SectionName)) return services.AddSingleton<IStateStore, InMemoryStateStore>();`. Змінні `enabledKey` і дубль коментаря зникають.

### Не входить

- Виправлення стилю й решта docstrings — наступний етап; «Дрібниці» рев'ю.
- `AddAdapterResilience`, стратегії запобіжників, предикати повторів (`IsTransient`, `IsRetryable`), таймаути — лише переносяться, не змінюються.
- Реєстрація `HealthOptions` у Core (`OutageWatch.Core/DependencyInjection.cs`): Core не посилається на Notifier.
- Назва файлу `OptionsServiceCollectionExtensions.cs`, `Program.cs`, #12 рев'ю (`host.Dispose()`).
- Лог «State: loaded» після попередження про нечитабельне значення (див. `Q3`).

## Інваріанти

- `C1`. Конвеєри `ScheduleSource.PipelineName`, `TelegramNotifier.PipelineName`, `GitHubVariableStateStore.PipelineName`: ті самі стратегії, ті самі предикати повторів і `Retry-After`, телеметрія вимкнена.
- `C2`. Валідація опцій: ті самі повідомлення, лише назви налаштувань без значень; нерозібране значення — лише назва секції; перевірка під час `NotifierHost.Build`.
- `C3`. Нечитабельний збережений стан → `null` і рівно одне попередження «State: the stored value cannot be read»; значення, ключ і PAT у лог не потрапляють.
- `C4`. `browser_failed`, `circuit_open`, `rate_limited`, `address_unreadable`, `address_rejected` → `Unavailable`; решта оголошених кодів → `Failed`.
- `C5`. Перевищено `Run:Timeout` → перевірку скасовано, Warning, без винятку; виняток перевірки виходить назовні.
- `C6`. `Telegram:Enabled` / `State:Enabled`: `true` → справжній адаптер; `false`, відсутній чи нерозібраний → запасний (нерозібраний ще й звітує валідація).
- `C7`. Час життя сервісів, `ValidateScopes`/`ValidateOnBuild`, жодних captive-залежностей.

## Навмисні дивацтва — не виправляти

- `Q1`. `ResilienceOptions` і `ScheduleOptions` реєструє кожен модуль, що їх читає, тож прив'язка й `ValidateOnStart` додаються кілька разів: модуль самодостатній для вибіркового підключення; валідатор додається один раз (`TryAddEnumerable`).
- `Q2`. Невідомий код у `DtekFailure.ToResult` → `Failed`, а не виняток: постійний збій — безпечніше припущення, і власник отримає сповіщення.
- `Q3`. Нечитабельний стан: після попередження лог пише «State: loaded» — так було й до етапу.

## Перевірка

| Пункт | Тести (`tests/OutageWatch.Tests/`) |
|---|---|
| `C1` | `Infrastructure/Resilience/ResiliencePipelineBuilderExtensionsTests`, `Infrastructure/Messengers/Telegram/TelegramNotifierTests` (повтори, 429, таймаут, circuit, ліміт, логи без токена), `Infrastructure/State/GitHub/GitHubVariableStateStoreTests` (повтори, таймаути, логи без PAT), `Infrastructure/Dtek/ScheduleSourceTests` |
| `C2` | `Hosting/NotifierHostTests`, `Infrastructure/State/DependencyInjectionTests`, `Infrastructure/Dtek/DtekOptionsTests` та інші `*OptionsTests` |
| `C3` | `GitHubVariableStateStoreTests.LoadAsync_ValueNotReadable_ReturnsNullAndWarns`, `LoadAsync_ResponseWithoutValue_ReturnsNullAndWarns`, `Store_SuccessAndFailure_LogsNeitherPatNorKeyNorValue`; `StateCodecTests` |
| `C4` | `Infrastructure/Dtek/DtekFailureTests` |
| `C5` | `Runner/CheckRunnerTests` |
| `C6` | `Infrastructure/Messengers/DependencyInjectionTests`, `Infrastructure/State/DependencyInjectionTests`, `NotifierHostTests.Build_UnparsableTelegramFlag_ReportsSectionWithoutValue` |
| `C7` | `Architecture/CaptiveDependencyTests`, `NotifierHostTests.Build_ScopedServiceResolvedFromRoot_Throws` |

## Готово, коли

- `S1`–`S7` виконано; `Schedule/DependencyInjection.cs`, `AddResilienceOptions`, обидва `ConfigurePipeline` і `KeyNotFoundException` у `DtekFailure` зникли (`grep` у `src/` і `tests/` порожній).
- `dotnet build OutageWatch.slnx -p:TreatWarningsAsErrors=true` без попереджень; `dotnet test --solution OutageWatch.slnx` зелений. До етапу: 437 тестів, 429 пройдено, 8 пропущено (`Explicit`); після — на 2 менше (`RunAsync_CallerCancels_PropagatesCancellation`, `Decode_ReadableValue_DoesNotWarn`), інших видалених тестів немає.
- Якщо є Docker — офлайн-тести браузера проходять: `docker compose -f compose.test.yaml run --rm --build offline-test`; якщо Docker немає, виконавець пише, що їх пропущено.

## Вже зроблено

- `S1`–`S7` виконано, по коміту на пункт, у порядку spec.
- Збірка з `TreatWarningsAsErrors` без попереджень; тести: 435, 427 пройдено, 8 пропущено (`Explicit`), на 2 менше за базу (видалено лише два заплановані тести).
- Офлайн-тести браузера в Docker (`compose.test.yaml`): 5 з 5 пройдено.
- `grep` у `src/` і `tests/` на `AddResilienceOptions`, `ConfigurePipeline`, `KeyNotFoundException`, `AddScheduleOptions` порожній.
