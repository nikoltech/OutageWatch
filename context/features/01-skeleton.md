# 1. Скелет солюшна

Складність: середня

## Мета

Робочий каркас застосунку «запуск-і-вихід», на який наступні етапи додають Domain, адаптери й логіку без змін у хості.

## Межі

Входить:
- Generic Host (`Host.CreateApplicationBuilder`) у `Program.cs`: одна перевірка через `ICheckSchedule` і вихід, без `host.RunAsync()`; токен скасування з таймаутом ~5 хв.
- Методи реєстрації `AddXxx(config)` для Core і кожного адаптера (поки порожні або із заглушками).
- Options: `appsettings.json`, `appsettings.{Environment}.json`, змінні оточення; валідація на старті.
- Polly: базова політика повторів (3 спроби з джитером, таймаути) для майбутніх адаптерів.
- Exit codes за правилами `configuration.md`.
- `ci.yml` на push і PR: build з `TreatWarningsAsErrors`, test; звіти тестів через `--results-directory` як артефакт.
- Захист від витоку секретів: перевірка секретів у CI (наприклад, gitleaks), увімкнені secret scanning і push protection у репозиторії.
- `.claude/settings.json`: заборона читати `.env`; дозвіл на `dotnet build` / `dotnet test`.

Не входить: доменні моделі, Playwright, реальний Telegram, сховище стану, workflow за розкладом.

## Граничні випадки

- Обов'язкове налаштування відсутнє або некоректне: хост не стартує, у лозі назва налаштування без його значення.
- Перевірка не вклалася в таймаут: скасування, а не зависання запуску.

## Готово, коли

- `dotnet build` без попереджень, `dotnet test` зелений (хоча б тест на старт хоста і валідацію Options) — і локально, і в CI.
- `dotnet run --project src/OutageWatch.Notifier` завершується з кодом 0.
- Жодних секретів чи персональних даних у конфігах репозиторію.

## Вже зроблено

- Проєкти за поточною структурою: `OutageWatch.Core`, `OutageWatch.Notifier`, `tests/OutageWatch.Tests` (xUnit v3).
- Теки шарів з `AGENTS.md`.
