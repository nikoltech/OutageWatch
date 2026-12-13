# Рев'ю коду, 13.12.2026

Рев'ю всього проєкту на `main` (`1a2d8fd`) після етапу 8. П'ять рев'юерів паралельно, кожен на своїй ділянці, лише читання; кожну знахідку звірено з кодом. Виправлення — `context/features/09-review-fixes.md`.

| Ділянка | Модель |
|---|---|
| `src/` проти документів і правил | Sonnet, medium |
| тести, проєктні файли, CI | Sonnet, medium |
| `Core` (`Domain` + `Application`): логіка | Opus, high |
| `Infrastructure/Dtek`: парсинг | Opus, high |
| шляхи витоку: Telegram, стан, помилки, `Runner`, `check.yml` | Opus, high |

Позначки: **П** — підтверджено в коді; **В** — правдоподібно, не відтворено; **Н** — навмисно, не виправляти.

## Серйозні

| # | Знахідка | Місце | Стан |
|---|---|---|---|
| 1 | Номер будинку — окремий короткий секрет; маскування GitHub замінює його на `***` у будь-якому рядку публічного логу (дати, номери рядків), і значення відновлюється з контексту | `check.yml` (`Dtek__House`) | П |
| 2 | Таймаут Playwright (`System.TimeoutException` з `GotoAsync`/`LaunchAsync`) не входить у `IsTransient`: без повторів, повз circuit breaker, виняток валить запуск замість `Unavailable(browser_failed)`; `PageTimeout` (15 с) менший за `AttemptTimeout` (30 с), тож саме він спрацьовує першим | `ScheduleSource.cs:54-55` | П |
| 3 | `ReadPageAsync` не передає `ct` у виклики Playwright, `fetch('/ua/ajax')` без таймауту: завислий запит не зупиняє ні `AttemptTimeout`, ні `Run:Timeout`; запуск висить до `timeout-minutes` джоба | `ScheduleSource.cs:57-116` | В |
| 4 | `image.yml` публікує `:latest` на кожен push у `main` незалежно від CI: коміт із червоними тестами потрапляє в образ, який запускає `check` | `image.yml` | П |
| 5 | Злиття двох відключень зі збереженням зовнішніх меж (10–11 і 13–14 → 10–14) дає `OutageChanged` з однаковими `Previous` і `Current`; у повідомленні «до 14:00 замість 14:00» | `SnapshotDiff.cs:77-78`, `ChangeSummary.cs:56-57` | П |
| 6 | Нечисловий `today` у `fact` (`"today": "…"` чи `null`): `TryGetInt64` кидає `InvalidOperationException`, ловиться лише `JsonException` — запуск падає замість `Failed(fact_unreadable)` | `FactParser.cs:34` | П |

## Середні

| # | Знахідка | Місце | Стан |
|---|---|---|---|
| 7 | `Blocked` + невдале надсилання: вихід до збереження `BlockedAt`, пауза `BlockedPause` не діє, поки Telegram недоступний, — кожен запуск знову йде на ДТЕК | `CheckScheduleUseCase.cs:49-59` | П |
| 8 | Знімок зі старішим `Today`, ніж збережений (кешована сторінка): `DayPublished` минулого дня й хибний `DayWithdrawn`, наступний запуск — повторний `DayPublished` | `SnapshotDiff.cs:57-60` | В |
| 9 | Офлайн-тести адаптера ДТЕК (`Explicit`, потребують Chromium) у CI не виконуються; Dockerfile у PR не збирається — поломка видна лише після злиття | `ci.yml`, `ScheduleSourceOfflineTests.cs` | П |
| 10 | Дії в `ci.yml` і `image.yml` не закріплені SHA (правило `ci.md`); `image.yml` без `concurrency` — два push можуть перезаписати `:latest` старішою збіркою | `ci.yml`, `image.yml` | П |
| 11 | `Notifier/AGENTS.md` обіцяє «адресу маскує фільтр логування» — фільтра немає; захист лише в дисципліні місць виклику | `src/OutageWatch.Notifier/AGENTS.md` | П |
| 12 | Виняток при `host.Dispose()` виходить повз `FailureReport`: рантайм друкує повний `ToString()` з текстами | `Program.cs:42-45` | П |

## Документи розходяться з кодом

| # | Знахідка | Стан |
|---|---|---|
| 13 | `configuration.md` не описує секцію `Run` (`Run:Timeout`, 5 хв, додатний) | П |
| 14 | `architecture.md`: дерево `Infrastructure/` без `Resilience/` і `Schedule/` | П |
| 15 | `Domain/AGENTS.md`: «поточний стан відносно "зараз"» — у Domain лише `IntervalAt`, решта в `ScheduleText` | П |
| 16 | `Dtek/AGENTS.md`: «парсери повертають лише код» — є ще `RejectedDate` | П |

## Не виправляти

| Знахідка | Чому |
|---|---|
| `address_rejected`, `address_unreadable` — `Unavailable`, а spec 03 каже `Failed` | Н: змінено у spec 04 і `configuration.md` |
| `RejectedDate` пишеться в лог | Н: spec 03 — лише рядок дати, щоб розібрати новий формат; ризик маскування закриває #1 |
| Не-JSON з маркером Incapsula → `Blocked` (сторінка помилки теж); сторінка без `DisconSchedule` → `Blocked` | Н: правило spec 03; інакше відрізнити WAF без реальних зразків нема чим |
| Збій зовнішнього скрипта → `ScheduleMissing` без повтору; неповне «завтра» → `Failed` усього знімка | В: без реальних зразків правило було б здогадом |
| `Telegram__ChatId` — окремий числовий секрет | 9–10 цифр: збіг із публічним текстом малоймовірний |
| `Sdk="Microsoft.Docker.Sdk"` у `.slnx` на Linux-CI | CI на `main` зелений |
| `timezone:` у `schedule` | не перевірено; розклад і так нерегулярний (`roadmap.md`) |
| Культура `uk-UA` залежить від ICU | образ Playwright на Ubuntu має ICU; live-тест показав правильні назви |
| `Run`, `HealthOptions` поза `AddValidatedOptions`, спільні `ResilienceOptions`/`ScheduleOptions`, singleton-сервіси | код виходу й поведінка відповідають `configuration.md`; один scope на процес |

## Спрощення

Окреме рев'ю (Opus, high): що видалити чи злити без втрати поведінки. Не розглядалися за рішенням власника: запобіжники (`Resilience`), межі шарів і портів, окремі типи результатів парсера.

| # | Що | Де | Вердикт | Оцінка |
|---|---|---|---|---|
| S1 | Реєстрація конвеєра запобіжників написана тричі: Dtek інлайн, Telegram і State — власні `ConfigurePipeline` | `*/DependencyInjection.cs`, `TelegramNotifier`, `GitHubVariableStateStore` | один помічник у `Resilience/` | ~25 рядків |
| S2 | Опції й валідатор реєструються двома рядками, по-різному (`TryAddEnumerable` / `AddSingleton`); `AddScheduleOptions` лише склеює їх | `OptionsServiceCollectionExtensions.cs`, `Schedule/DependencyInjection.cs` | `AddValidatedOptions<TOptions, TValidator>`; файл видалити | 1 файл, ~25 рядків |
| S3 | «Збережене значення не читається» пишеться в лог двічі: кодек і сховище | `StateCodec.cs:47`, `GitHubVariableStateStore.cs:101` | кодек повертає null без логера | ~10 рядків |
| S4 | `DtekFailure`: словник і enum для вибору так/ні | `DtekFailure.cs` | один набір тимчасових кодів | ~15 рядків |
| S5 | `CheckRunner.RunAsync(ct = default)`: продакшн не передає токен, параметр — лише для тесту | `CheckRunner.cs:13` | прибрати параметр і тест | ~15 рядків |
| S6 | Коментарі, що повторюють назву | `Notification`, `CheckState`, `SourceResult`, `ResilienceOptions`, `GitHubStateOptions`, `GitHubVariableStateStore` | прибрати | ~7 рядків |
| S7 | Перевірка `Enabled` двічі з тим самим коментарем | `Messengers/`, `State/DependencyInjection.cs` | один `IsEnabled` | ~4 рядки |

Залишити: папки `Schedule/` і `Resilience/` (спільні для кількох адаптерів; інакше адаптери посилалися б один на одного чи Polly потрапив би в Core), `ICheckSchedule` (єдиний публічний вхід у Core), `IPageSetup` (межа I/O, яку замінюють тести). Docstrings на internal-типах здебільшого містять контракт, якого назва не каже; суперечать `comments.md` — змінити правило, а не код.

Рішення власника: S1–S7 — окремий етап після spec 09; виправлення стилю — ще один етап після нього; docstrings, що повторюють назву, прибираються там за правилом `comments.md`, зміненим у гілці spec 09 («only where the name and signature don't state the contract — public or internal»).

Разом: ~1 файл і ~100 рядків. Гіпотеза «забагато шарів» не підтвердилася: зайве — дублювання реєстрацій, а не структура.

## Дрібниці (лише у звіті)

- Код: неіменовані `bool`-аргументи (`HealthPolicy.cs:14-23`); публічні члени після приватних (`ChangeSummary.cs:80-82`); ланцюжки з 3+ викликів в один рядок; рядки >120 символів; назви повторюють папку (`Telegram/TelegramNotifier`…); ім'я `HttpClient` `"telegram"` без операції.
- Коментарі: docstrings на internal-типах; `#pragma CA1873` з коментарем, що повторює назву правила.
- Тести: `Assert.NotNull(GetRequiredService…)` не може впасти; `RunAsync_CancelledMidScenario…` не скасовує токен; magic values у тестах конфігурації за замовчуванням; round-trip `StateCodec` через той самий DTO; немає тестів кодів виходу `Program`, поведінки `LogNotifier` і `InMemoryStateStore`, `Architecture/`-тестів залежностей адаптерів; тавтологічні тести record-рівності; назви з двома сегментами.
- Збірка: однакові `src/` і `tests/Directory.Build.props`; `TreatWarningsAsErrors` лише в CI; зайві `Microsoft.NET.Test.Sdk`/`xunit.runner.visualstudio`; Dockerfile відновлює тестовий проєкт у збірці образу; немає кешу NuGet; назва артефакту без `run_attempt`; `push` у CI лише для `main`; smoke-запуску в CI немає.
- `DaySchedule.Hours` не копіюється після перевірки (мутабельний список ззовні).
