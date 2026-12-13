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
│        ├─ Messengers/           сповіщення: тексти, розмітка й надсилання
│        ├─ Resilience/           спільний помічник модулів, не адаптер
│        ├─ Schedule/             спільний помічник модулів, не адаптер
│        └─ State/                зашифрований стан
├─ tests/
│  └─ OutageWatch.Tests           один тестовий проєкт
├─ .github/workflows/             ci.yml, image.yml (образ у GHCR), check.yml (розклад)
└─ docs/
   ├─ adr/                        ADR, індекс `index.md`
   └─ research/                   дослідження, індекс `index.md`
```

Залежності: `Notifier → Core`; `Core` не посилається на інші проєкти солюшна (межу тримає компілятор). Усередині Core: `Application → Domain`. Адаптери в `Infrastructure/` не посилаються один на одного (за бажання — тест архітектури: NetArchTest / ArchUnitNET).

## Шари

- **Domain** — моделі графіка, склейка годин в інтервали, диф знімків. Чисті функції, без I/O і без залежностей. Заходити: усе, що стосується того, що вважати зміною і як виглядає графік як дані.
- **Application** — сценарій «перевірити → порівняти → сповістити» (`CheckScheduleUseCase`, точка входу `ICheckSchedule`), `HealthPolicy` і порти. Заходити: зміна порядку дій, правил сповіщень про поломку, контрактів портів.
- **Notifier (корінь)** — composition root: хост, DI, Options, логування, exit codes. Заходити: реєстрація нового адаптера, конфігурація, поведінка запуску.
- **Infrastructure/Dtek** — реалізація `IScheduleSource`: сторінка ДТЕК через Playwright, розпізнавання WAF.
- **Infrastructure/Messengers** — реалізації `INotifier`: формулювання пишуться один раз (`MessageText`), канали (`Telegram`, `WhatsApp`) лише розмічають; надсилає Telegram.
- **Infrastructure/State** — реалізації `IStateStore`: зашифрований стан у змінній репозиторію GitHub (`State:Enabled`), інакше в пам'яті. Збої сховища — винятки.

## Наскрізні контракти

Те, що треба враховувати, навіть не заходячи в шар:

- Порти (Application): `IScheduleSource`, `IStateStore`, `INotifier`; формулювання — лише в `MessageText`, канали лише розмічають; `IRenderer` відкладено разом з картинками. `Notification` і `CheckState` — дані без розмітки й без знання про сховище.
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

За потреби Core і Infrastructure розділяються на окремі проєкти `OutageWatch.Domain`, `.Application`, `.Infrastructure` (один, теки за адаптерами) і `.Notifier`, з тестовим проєктом на кожен; workflow `ci.yml` (build + test). Лише за рішенням власника; потребує оновлення просторів імен (Sync namespaces). Окремі проєкти для адаптерів — лише при реальній потребі (наприклад, другий хост без Playwright).
