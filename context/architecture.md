# Архітектура

Загальна картина, потрібна до входу в будь-який шар. Деталі реалізації шару — в його власному `AGENTS.md` (див. «Інструкції шарів»).

## Поточна структура (схема 4.1, за YAGNI)

```
OutageWatch.slnx
├─ src/
│  ├─ OutageWatch.Core
│  │  ├─ Domain/                  моделі та правила графіків
│  │  └─ Application/             сценарій і порти
│  └─ OutageWatch.Notifier        Program.cs: composition root
│     └─ Infrastructure/
│        ├─ Dtek/                 джерело даних (Playwright)
│        ├─ Telegram/             надсилання і форматування для Telegram
│        └─ State/                зашифрований стан
├─ tests/
│  └─ OutageWatch.Tests           один тестовий проєкт
└─ docs/
   └─ adr/                        ADR (етап 6)
```

Залежності: `Notifier → Core`; `Core` ні на що не посилається (межу тримає компілятор). Усередині Core: `Application → Domain`. Адаптери в `Infrastructure/` не посилаються один на одного (за бажання — тест архітектури: NetArchTest / ArchUnitNET).

## Шари

- **Domain** — моделі графіка, склейка годин в інтервали, диф знімків. Чисті функції, без I/O і без залежностей. Заходити: усе, що стосується того, що вважати зміною і як виглядає графік як дані.
- **Application** — сценарій «перевірити → порівняти → сповістити» (`CheckScheduleUseCase`, точка входу `ICheckSchedule`), `HealthPolicy` і порти. Заходити: зміна порядку дій, правил сповіщень про поломку, контрактів портів.
- **Notifier (корінь)** — composition root: хост, DI, Options, логування, exit codes. Заходити: реєстрація нового адаптера, конфігурація, поведінка запуску.
- **Infrastructure/Dtek** — реалізація `IScheduleSource`: сторінка ДТЕК через Playwright, розпізнавання WAF.
- **Infrastructure/Telegram** — реалізації `INotifier` і `IMessageFormatter` для Telegram.
- **Infrastructure/State** — реалізація `IStateStore`.
- **Майбутні канали** — `Infrastructure/WhatsApp`, `Infrastructure/Viber`: кожен зі своїм форматувальником. Спільної теки форматування немає.

## Наскрізні контракти

Те, що треба враховувати, навіть не заходячи в шар:

- Порти (Application): `IScheduleSource`, `IStateStore`, `INotifier`, `IMessageFormatter`; `IRenderer` відкладено разом з картинками.
- Джерело повертає `SourceResult<Snapshot>` (успіх / заблоковано WAF / помилка парсингу) — результат, а не виняток.
- Стан зберігається тільки після успішного надсилання (ідемпотентність).
- Диф рахується на рівні інтервалів, а не годин.
- Запуск-і-вихід: одна перевірка, далі завершення; постійного циклу немає.
- Кожен шар / адаптер має свій метод реєстрації `AddXxx(config)`; `Program.cs` лише їх викликає. Окремий проєкт для composition root не робимо, поки немає другого хоста.
- Конфігурація, стійкість і exit codes — `configuration.md`.

## Інструкції шарів

- Кожна тека шару або адаптера має власний `AGENTS.md` з деталями, потрібними лише всередині неї. Агент завантажує його тільки коли працює в цій теці.
- Поруч лежить `CLAUDE.md` з одним рядком `@AGENTS.md`: Claude Code підхоплює вкладені `CLAUDE.md`, а через імпорт отримує той самий вміст. Інші агенти (Codex тощо) читають вкладені `AGENTS.md` напряму.
- Сюди (в `architecture.md`) — лише те, що потрібно до входу в шар: його роль, межі, контракти назовні. Усе інше — в `AGENTS.md` шару.
- Новий шар або адаптер створюється разом зі своїми `AGENTS.md` і `CLAUDE.md`, а в цьому файлі додається рядок у «Шари».

## Простори імен

Відповідають реальним папкам: `OutageWatch.Core.Domain`, `OutageWatch.Core.Application`, `OutageWatch.Notifier.Infrastructure.Dtek` тощо; file-scoped `namespace`. `RootNamespace` не змінюємо.

## Майбутня структура (схема 4.2) — поки не чіпаємо

Перехід лише за рішенням власника; потребує оновлення просторів імен (Sync namespaces).

```
src/
├─ OutageWatch.Domain
├─ OutageWatch.Application
├─ OutageWatch.Infrastructure     один проєкт, теки за адаптерами
└─ OutageWatch.Notifier           composition root
tests/
├─ OutageWatch.Domain.Tests
├─ OutageWatch.Application.Tests
└─ OutageWatch.Infrastructure.Tests
.github/workflows/  ci.yml (build + test), check.yml (розклад)
docs/adr/, README.md
```

Окремі проєкти для адаптерів — лише при реальній потребі (наприклад, другий хост без Playwright).

## ADR (записати на етапі 6)

GitHub Actions замість VPS / хмари Claude; Playwright замість HttpClient; стан у змінній репозиторію замість файлів / БД; Telegram замість Viber / WhatsApp; короткі запуски замість постійного циклу; вибір архітектури.
