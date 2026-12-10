# 1. Скелет солюшна

Складність: середня

## Мета

Робочий каркас застосунку «запуск-і-вихід», на який наступні етапи додають Domain, адаптери й логіку без змін у хості.

## Межі

Входить:
- Generic Host (`Host.CreateApplicationBuilder`) у `Program.cs`: одна перевірка через `ICheckSchedule` і вихід, без `host.RunAsync()`; токен скасування з таймаутом із `RunOptions`. Хост збирає один метод, який викликають і `Program.cs`, і тести; тести процес не запускають.
- Методи реєстрації `AddXxx` для Core і кожного адаптера (поки порожні або із заглушками) і `AddInfrastructure(config)`, що підключає всі адаптери.
- Тест на captive dependencies (lifestyle mismatch): жоден singleton не бере scoped чи transient через конструктор.
- Options: `appsettings.json`, `appsettings.{Environment}.json`, змінні оточення; валідація на старті. Клас Options лежить у модулі, що його використовує. У скелеті лише `TelegramOptions { Enabled, BotToken, ChatId }` (токен і чат обов'язкові лише при `Enabled`; у репозиторії `Enabled=false`) і `RunOptions { Timeout }` (за замовчуванням 5 хв).
- Polly через `Microsoft.Extensions.Resilience`: спільна політика (3 спроби з джитером, таймаут спроби) як розширення builder'а; іменованих pipeline у скелеті немає.
- Exit codes за правилами `configuration.md`: один try/catch навколо запуску в `Program.cs`.
- `global.json`: SDK 10 на feature band, встановленому локально (`rollForward: latestPatch`); CI читає його (`global-json-file`).
- `ci.yml` на push у `main` і на PR: build з `TreatWarningsAsErrors`, test; звіти тестів через `--results-directory` як артефакт.
- Захист від витоку секретів: gitleaks CLI окремим кроком `ci.yml`, увімкнені secret scanning і push protection у репозиторії.
- `.claude/settings.json`: заборона читати `.env`; дозвіл на `dotnet build` / `dotnet test`.

Не входить: доменні моделі, Playwright, реальний Telegram, сховище стану, workflow за розкладом.

## Граничні випадки

- Обов'язкове налаштування відсутнє або некоректне: хост не стартує, у повідомленні про помилку — назва секції чи налаштування без значення.
- Перевірка не вклалася в таймаут: скасування, а не зависання запуску.

## Готово, коли

- `dotnet build` без попереджень, `dotnet test` зелений (хоча б тест на старт хоста і валідацію Options) — і локально, і в CI.
- `dotnet run --project src/OutageWatch.Notifier` завершується з кодом 0.
- Жодних секретів чи персональних даних у конфігах репозиторію.

## Вже зроблено

- Проєкти за поточною структурою: `OutageWatch.Core`, `OutageWatch.Notifier`, `tests/OutageWatch.Tests` (xUnit v3). Теки шарів з `AGENTS.md`.
- Хост «запуск-і-вихід»: `NotifierHost.Build` (єдине місце збирання хоста для `Program.cs` і тестів), `CheckRunner` із таймаутом із `RunOptions`, `ICheckSchedule` із порожнім `CheckScheduleUseCase`.
- Реєстрація: `AddCore`, `AddRunner`, `AddDtek`, `AddTelegram`, `AddState`, `AddInfrastructure(config)`; `ValidateScopes` і `ValidateOnBuild` у всіх середовищах.
- Options: `TelegramOptions`, `RunOptions`; валідація на старті, помилки за секціями без значень.
- Стійкість: `AddAdapterResilience` (3 спроби з джитером, таймаут спроби).
- Exit codes: один `try` у `Program.cs`; звіт про збій — типи й стеки без повідомлень винятків.
- Тести (22): хост і Options, `CheckRunner`, `FailureReport`, стійкість, captive dependencies (`Architecture/`).
- `global.json` (SDK 10.0.400, `latestPatch`), `ci.yml` (build, test, артефакт звітів, gitleaks), `.claude/settings.json`.
- Вручну: secret scanning і push protection увімкнені; CI зелений.
