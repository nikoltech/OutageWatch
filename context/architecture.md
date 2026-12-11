# Архітектура

Загальна картина, потрібна до входу в будь-який шар. Деталі реалізації шару — в його власному `AGENTS.md`.

## Поточна структура (за YAGNI)

```
OutageWatch.slnx
├─ src/
│  ├─ OutageWatch.Core
│  │  ├─ Domain/                  моделі та правила графіків
│  │  └─ Application/             сценарій і порти
│  └─ OutageWatch.Notifier        composition root; Program.cs — вхід
│     ├─ Configuration/           спільна реєстрація Options із валідацією
│     ├─ Hosting/                 збирання хоста, звіт про збій
│     ├─ Runner/                  запуск однієї перевірки з таймаутом
│     └─ Infrastructure/
│        ├─ Dtek/                 джерело даних (Playwright)
│        ├─ Telegram/             надсилання і форматування для Telegram
│        └─ State/                зашифрований стан
├─ tests/
│  └─ OutageWatch.Tests           один тестовий проєкт
└─ docs/
   └─ adr/                        ADR (етап 7)
```

Залежності: `Notifier → Core`; `Core` не посилається на інші проєкти солюшна (межу тримає компілятор). Усередині Core: `Application → Domain`. Адаптери в `Infrastructure/` не посилаються один на одного (за бажання — тест архітектури: NetArchTest / ArchUnitNET).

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

- Порти (Application): `IScheduleSource`, `IStateStore`, `INotifier`; `IMessageFormatter` — всередині адаптерів каналів, не порт Application; `IRenderer` відкладено разом з картинками. `Notification` і `CheckState` — дані без розмітки й без знання про сховище.
- Джерело повертає `SourceResult` (`Ok` / `Blocked` — WAF / `ScheduleMissing` — графік відсутній / `Unavailable` — тимчасовий збій / `Failed` — постійний) — результат, а не виняток і не хибне «графік змінився». Пороги й повідомлення про збої — у `HealthPolicy`, не в адаптері.
- Час: момент береться лише з `TimeProvider.GetUtcNow()`; графік лишається в часі ДТЕК (`Schedule:TimeZone`), переводять лише адаптери; `TimeProvider` реєструє корінь. Заборона читати годинник і пояс машини — у збірці (`BannedSymbols.txt`).
- Стан зберігається тільки після успішного надсилання (ідемпотентність).
- Диф рахується на рівні інтервалів, а не годин.
- Запуск-і-вихід: одна перевірка, далі завершення; постійного циклу немає.
- Кожен шар / адаптер має свій метод реєстрації `AddXxx`; `Program.cs` лише їх викликає. Адаптери підключаються разом через `AddInfrastructure(config)`. Окремий проєкт для composition root не робимо, поки немає другого хоста.
- Конфігурація, стійкість і exit codes — `configuration.md`.

## Простори імен

Відповідають реальним папкам: `OutageWatch.Core.Domain`, `OutageWatch.Core.Application`, `OutageWatch.Notifier.Infrastructure.Dtek` тощо; file-scoped `namespace`. `RootNamespace` не змінюємо.

## Майбутня структура — поки не чіпаємо

За потреби Core і Infrastructure розділяються на окремі проєкти `OutageWatch.Domain`, `.Application`, `.Infrastructure` (один, теки за адаптерами) і `.Notifier`, з тестовим проєктом на кожен; workflow `ci.yml` (build + test) і `check.yml` (розклад). Лише за рішенням власника; потребує оновлення просторів імен (Sync namespaces). Окремі проєкти для адаптерів — лише при реальній потребі (наприклад, другий хост без Playwright).

## ADR (записати на етапі 7)

GitHub Actions замість VPS / хмари Claude; Playwright замість HttpClient; стан у змінній репозиторію замість файлів / БД; Telegram замість Viber / WhatsApp; короткі запуски замість постійного циклу; вибір архітектури; SDK закріплений у `global.json` (`rollForward: latestPatch`), CI читає його звідти; один метод збирання хоста для `Program.cs` і тестів; джерело повертає `SourceResult`, а не виняток; захист сервісу ДТЕК (блокування зайвих ресурсів, circuit breaker і ліміт звернень, без обходу WAF); значення за замовчуванням лише в `appsettings.json`; `TimeProvider` замість системного годинника, заборона в збірці через `BannedApiAnalyzers`; телеметрія Polly вимкнена для адаптера через приватність; браузерні тести — офлайн на записі сторінки, живий тест один і лише `Explicit`.
