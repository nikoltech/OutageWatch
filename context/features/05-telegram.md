# 5. Telegram

Складність: середня

## Мета

Справжнє надсилання в Telegram замість заглушки `LogNotifier`: текст кожного виду `Notification` і кнопка «В WhatsApp» з тим самим текстом для пересилання. Формулювання пишуться один раз, канали лише розмічають.

## Межі

### Структура

Шар `Infrastructure/Messengers` замінює `Infrastructure/Telegram`. Підтеки групують файли всередині одного шару й шарами не є:

```
Infrastructure/Messengers/
├─ AGENTS.md, CLAUDE.md   замість Telegram/AGENTS.md, Telegram/CLAUDE.md
├─ DependencyInjection.cs AddMessengers(config) замість AddTelegram
├─ LogNotifier.cs         заглушка, коли надсилання вимкнене
├─ MessageText/           що сказати: формулювання, без розмітки
├─ Telegram/              як розмітити й надіслати
└─ WhatsApp/              як розмітити текст для пересилання
```

| Частина | Знає | Не знає |
|---|---|---|
| `MessageText` | формулювання, порядок рядків, що минуле й що поточне | розмітку, екранування, надсилання |
| `Telegram`, `WhatsApp` | розмітку свого каналу та екранування | формулювання |
| `Telegram` | Bot API, кнопку, повтори, класифікацію помилок | коли надсилати (вирішує Application) |

### Входить

- `MessageText`:
  - `MessageTextBuilder`: (`Notification`, `TimeZoneInfo`) → `StyledText`. Пояс — `Schedule:TimeZone`; «зараз» — `CheckedAt`. Дати й назви днів — культура `uk-UA`.
  - Модель: `StyledText` (рядки) → `TextLine` → `TextSpan(string Text, SpanRole Role)`, `SpanRole`: `Normal` / `Past` / `Current`. Роль за змістом, не за виглядом: як показати минуле, вирішує канал.
- Форматувальники — окремі класи, без спільного інтерфейсу (у кожного один споживач):
  - `TelegramFormatter`: HTML; `Past` → `<s>`, `Current` → `<b>`; весь текст екранується (зокрема рядки ДТЕК у `AddressOutage`).
  - `WhatsAppFormatter`: `Past` → `~…~`, `Current` → `*…*`.
- Тексти (основа; доопрацювання — етап 8). Повідомлення про графік, для `CurrentSchedule` і `ScheduleChanged`:

  ```
  📅 Графік змінився · неділя, 6 грудня          ← CurrentSchedule: «📅 Графік відключень»
  ⚠️ Відключення за адресою: <Type>, <Reason>, до 18:00 7 грудня   ← лише якщо є AddressOutage

  Підчерга 3.1
  🔴 Світла немає до 18:00                        ← «🟢 Світло є до …»; «до кінця дня», якщо інтервал до 24:00
  Сьогодні, 6 грудня
  🟢 00:00 – 15:30 · 15 год 30 хв                ← Past
  🔴 15:30 – 18:00 · 2 год 30 хв · було 15:30 – 20:00   ← Current; OutageChanged
  🟢 18:00 – 24:00 · 6 год
  ❌ Скасовано: 21:00 – 22:00                      ← OutageRemoved
  Завтра, 7 грудня · 🆕                           ← DayPublished
  🔴 07:30 – 14:00 · 6 год 30 хв · 🆕              ← OutageAdded

  Підчерга 4.2
  …
  Усі підчерги будинку: 3.1, 4.2, 5.1            ← лише якщо їх більше двох
  Зміни є також у підчергах: 5.1                  ← лише якщо змінилися непоказані

  ДТЕК Одеса, оновлено 6 грудня о 14:20           ← UpdatedAt
  ```

  - Графіки — лише перших двох підчерг у порядку ДТЕК. Назва підчерги — `QueueId` без префікса `GPV`.
  - Завтра немає → `Завтра — ще не опублікований.`; `DayWithdrawn` → `Завтра: графік знято`.
  - `AddressOutageChanged`: нове чи змінене відключення → рядок адреси з `🆕`; скінчилося → `✅ Відключення за адресою скінчилось`.
  - Зміни минулих інтервалів показуються так само; минулі інтервали лишаються `Past`.
  - `QueueAdded` / `QueueRemoved` у `ScheduleChanged` рядка не дають: про них уже сповістив `QueuesChanged`, надісланий перед ним.
  - Тривалість: `15 год 30 хв`, `6 год`, `30 хв`.
- Службові тексти, без кнопки й без технічних деталей (код збою лише в лозі, його вже пише `CheckScheduleUseCase`):
  - `QueuesChanged`: `🔀 Змінилися підчерги будинку: було 3.1 → стало 3.1, 4.2`
  - `SourceUnavailable` (будь-який вид збою): `⚠️ Графік тимчасово недоступний з 14:05. Напишемо, щойно він з'явиться.`
  - `SourceRecovered`: `✅ Графік знову доступний`
- `TelegramNotifier : INotifier`, пакет `Telegram.Bot` (остання стабільна 22.x):
  - `sendMessage`: `ChatId`, текст `TelegramFormatter`, `ParseMode.Html`; для `CurrentSchedule` і `ScheduleChanged` — одна inline-кнопка `В WhatsApp` з URL `https://wa.me/?text=<URL-кодований текст WhatsAppFormatter>`. Кнопки Viber немає: Bot API приймає в кнопці лише HTTP і `tg://`, а не `viber://`.
  - `TelegramBotClient` отримує `HttpClient` з `IHttpClientFactory` (іменований клієнт модуля); у цього клієнта стандартне логування вимкнене (`RemoveAllLoggers`): токен стоїть у шляху URL, а .NET приховує в логах лише query.
  - Повтори — власний іменований конвеєр через `AddAdapterResilience` з тими ж Options `Resilience`; телеметрія Polly вимкнена, як у ДТЕК. `AddAdapterResilience` отримує необов'язковий параметр `retryAfter: Func<Exception, TimeSpan?>`: повертає значення → затримка повтору саме така, інакше — як зараз (`RetryDelay`, експоненційно). ДТЕК його не передає, його поведінка не змінюється.
  - Помилки класифікуються за `ApiRequestException.ErrorCode`, а не за типом винятку:

    | Що сталося | Повтор | Після повторів |
    |---|---|---|
    | `RequestException` без коду (мережа) | так | `false` |
    | `ApiRequestException`, код ≥ 500 | так | `false` |
    | `ApiRequestException`, код 429 | так, із затримкою `RetryAfter`; `RetryAfter` більший за `Resilience:AttemptTimeout` → без повтору | `false` |
    | `TimeoutRejectedException`, `BrokenCircuitException`, `RateLimiterRejectedException` (Polly) | — | `false` |
    | `ApiRequestException`, будь-який інший код (401, 403, 400: токен, чат, розмітка, довжина) | ні | виняток → код 1 |
    | `OperationCanceledException` (скасування запуску) | ні | іде нагору, як на етапі 4 |

  - Лог: лише вид повідомлення і результат; без тексту, підчерг і токена.
- Конфігурація: `TelegramOptions` (`Enabled`, `BotToken`, `ChatId`) переходить у `Messengers/Telegram` без змін валідації. `AddMessengers(config)`: `Telegram:Enabled` = `true` → `TelegramNotifier`, інакше `LogNotifier` (і поломки теж лише в лог). `.env.example` і `compose.yaml` — `Telegram__Enabled`, `Telegram__BotToken`, `Telegram__ChatId`.
- Контекст:
  - `architecture.md`: дерево (`Messengers` замість `Telegram`), рядок шару, рядок «Майбутні канали…» прибрати; у контрактах `IMessageFormatter` замінити правилом «формулювання — лише в `MessageText`, канали лише розмічають».
  - `Application/AGENTS.md`: рядок `IMessageFormatter` прибрати.
  - `Messengers/AGENTS.md` замість `Telegram/AGENTS.md`: структура, правило формулювань, `viber://` неприпустимий, вимкнене логування клієнта.
  - `project-overview.md`: «текст + кнопка «В WhatsApp»» замість кнопок WhatsApp і Viber.
  - `configuration.md`: ключі `Telegram`, класифікація помилок Telegram у «Exit codes».
  - `message-format.md`: тексти вище як поточний формат.
  - `roadmap.md`: ризик «зламався сам Telegram — збою не видно» закритий (401/403/400 → код 1); у можливі доробки — Viber (лише через сторінку-перенаправлення); ручний крок етапу 7 — ще `Telegram__BotToken`, `Telegram__ChatId` у GitHub Secrets.
  - `docs/research/messenger.md`: кнопка Viber — Bot API приймає в кнопці лише HTTP і `tg://`; варіанти: сторінка-перенаправлення, окреме повідомлення для копіювання.
  - ADR у `docs/adr/` і рядки в `index.md`: `0007` — `Telegram.Bot` замість `HttpClient` (розширений формат, з розглянутими варіантами); `0008` — шар `Messengers`: формулювання в `MessageText`, канали лише розмічають.
- Тести:
  - `MessageTextBuilder`: кожен вид `Notification`; кожен вид `ScheduleChange`; `Past` / `Current` на межі інтервалу й опівночі; `CheckedAt` в іншому дні, ніж `Today` знімка; DST-день `Europe/Kyiv`; одна, дві й три підчерги; зміни лише в непоказаній підчерзі; без завтра; з `AddressOutage` і без.
  - Форматувальники: розмітка ролей; HTML-екранування `<`, `>`, `&` у рядках ДТЕК.
  - `TelegramNotifier` офлайн, на `HttpMessageHandler` з відповідями, складеними за документацією Bot API; відповідь успіху після ручних кроків замінюється записом живого виклику, очищеним від токена й chat id. Випадки: успіх; мережа → повтор → `false`; 5xx → повтор → `false`; 429 → повтор через `RetryAfter`; довгий `RetryAfter` → `false`; винятки Polly → `false`; 401 / 400 → виняток; скасування → `OperationCanceledException`; кнопка лише у двох видів; URL кнопки декодується в текст `WhatsAppFormatter`.
  - `AddAdapterResilience`: затримка з `retryAfter`; без нього — як раніше.
  - Токен не потрапляє в лог (перехоплений логер, успіх і збій).
  - `AddMessengers`: `Enabled` → `TelegramNotifier`, інакше `LogNotifier`; хост збирається, тест captive dependencies зелений.
  - Живий тест — один `Explicit`, один виклик: `ScheduleChanged` з двома підчергами, минулим і поточним інтервалом, змінами й відключенням за адресою, з кнопкою. Решту видів покривають офлайн-тести.

### Не входить

Viber; картинки (етап 9); команди бота й кнопка «Оновити»; довжина понад 4096 символів (Telegram поверне 400 → код 1, видно); екранування символів розмітки WhatsApp у рядках ДТЕК; справжнє сховище (етап 6); workflow і Secrets у GitHub (етап 7); доопрацювання текстів (етап 8).

## Граничні випадки

- `CheckedAt` після опівночі, а знімок ще вчорашній → усі інтервали дня `Today` — `Past`; поточний стан — з дня, що збігається з датою `CheckedAt`; такого дня немає → рядка поточного стану немає.
- `CheckedAt` рівно на межі інтервалів → поточний — той, що починається в цю мить (`DaySchedule.IntervalAt`).
- Інтервал до 24:00 → «до кінця дня».
- Відключення за адресою без `End` → без «до …».
- Одна підчерга → без переліку всіх; три й більше → графіки двох, перелік усіх.
- Перехід на літній / зимовий час: `CheckedAt` переводиться в пояс `Schedule:TimeZone`, день графіка лишається 24 години.
- `Telegram:Enabled` = `false` → нічого не надсилається, зокрема поломки; код 0.
- Збій надсилання першого з кількох повідомлень → решта не надсилається (поведінка етапу 4, не змінюється).

## Готово, коли

- Усі пункти «Входить» і граничні випадки покриті тестами; `dotnet build` без попереджень, `dotnet test` зелений — локально і в CI.
- `docker compose run --rm --build notifier` з `Telegram__Enabled=false` → код 0, у лозі вид повідомлення.
- Стоп-точка: все вище виконано → «готово до перевірки», виконавець чекає власника й етап не закриває.
- Ручні кроки власника — одним заходом після стоп-точки: створює бота через BotFather, отримує `ChatId`, вписує `Telegram__BotToken`, `Telegram__ChatId`, `Telegram__Enabled=true` у `.env`.
- Після ручних кроків виконавець і власник:
  - відповідь успіху в офлайн-тестах `TelegramNotifier` замінено записом живого виклику;
  - живий тест і `docker compose run --rm --build notifier` → повідомлення в чаті, розмітка правильна, токена в лозі немає;
  - кнопка «В WhatsApp» відкриває WhatsApp з повним текстом графіка двох підчерг; якщо Telegram відхиляє URL чи WhatsApp обрізає текст — зупинитися й доповісти.

## Вже зроблено

- Виконано все до стоп-точки: шар `Messengers` (`MessageText`, `Telegram`, `WhatsApp`), `TelegramNotifier`, `retryAfter` у `AddAdapterResilience`, тести (офлайн і `Explicit` живий), контекст, ADR 0007 і 0008; `docker compose run --rm --build notifier` з `Telegram__Enabled=false` → код 0, у лозі `CurrentSchedule`.
- `ScheduleOptions` перенесено з `Dtek` у `Infrastructure/Schedule` (`AddScheduleOptions`): пояс потрібен і `Messengers`, а адаптери не посилаються один на одного.
- Додано явний пакет `Microsoft.Extensions.Http` (`IHttpClientFactory`).
- Telegram.Bot надсилає `parse_mode` як `Html`; чи приймає Telegram такий запис, покаже живий тест.
- Ручні кроки власника виконано: бот створено, `ChatId` отримано, `Telegram__BotToken`, `Telegram__ChatId`, `Telegram__Enabled=true` у `.env`.
- Живий тест і `docker compose run` (2026-12-11): повідомлення дійшло, розмітка правильна, токена в лозі немає; кнопка «В WhatsApp» передає повний текст. У WhatsApp Desktop емодзі з посилання `wa.me` показуються як `�`, на телефоні — цілі; код не змінюємо.
- Відповідь успіху в офлайн-тестах `TelegramNotifier` замінено записом живого виклику (`sent-message.json`, особисті поля замінено вигаданими); відповіді 429, 5xx, 401, 400 лишаються складеними за документацією.
- Усе з «Готово, коли» виконано; чекає перевірки власника.
