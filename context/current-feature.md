# Поточний етап: 1. Скелет солюшна

## Мета

Робочий каркас застосунку «запуск-і-вихід», на який наступні етапи додають Domain, адаптери й логіку без змін у хості.

## Вже зроблено

- Проєкти за схемою 4.1: `OutageWatch.Core`, `OutageWatch.Notifier`, `tests/OutageWatch.Tests` (xUnit v3).
- Теки шарів з `AGENTS.md`.

## Межі етапу

Входить:
- Generic Host (`Host.CreateApplicationBuilder`) у `Program.cs`: одна перевірка через `ICheckSchedule` і вихід, без `host.RunAsync()`; токен скасування з таймаутом ~5 хв.
- Методи реєстрації `AddXxx(config)` для Core і кожного адаптера (поки порожні або із заглушками).
- Options: `appsettings.json`, `appsettings.{Environment}.json`, змінні оточення; валідація на старті.
- Polly: базова політика повторів (3 спроби з джитером, таймаути) для майбутніх адаптерів.
- Exit codes за правилами `configuration.md`.

Не входить: доменні моделі, Playwright, реальний Telegram, сховище стану.

## Готово, коли

- `dotnet build` без попереджень, `dotnet test` зелений (хоча б тест на старт хоста і валідацію Options).
- `dotnet run --project src/OutageWatch.Notifier` завершується з кодом 0.
- Жодних секретів чи персональних даних у конфігах репозиторію.
