# 3. Джерело ДТЕК

Складність: середня

## Мета

`IScheduleSource` на сайті ДТЕК: за адресою з'ясувати підчерги будинку (скільки б їх не було), прочитати їхні графіки й поточне відключення і повернути `Snapshot` або причину, чому його немає. Domain етапу 2 розширюється на кілька підчерг; образ застосунку — на Playwright-образі.

## Межі

Входить:
- Domain, кілька підчерг:
  - `QueueSchedule(QueueId Queue, DaySchedule Today, DaySchedule? Tomorrow)`; `Tomorrow.Date` = `Today.Date` + 1 день, інакше `ArgumentException` (правило переходить сюди зі `Snapshot`).
  - `Snapshot(IReadOnlyList<QueueSchedule> Queues, AddressOutage? AddressOutage, DateTime UpdatedAt)`: щонайменше одна підчерга, без повторів, порядок — як у ДТЕК; у всіх однакові `Today.Date` і наявність `Tomorrow`; інакше `ArgumentException`.
  - Зміни днів та інтервалів отримують `QueueId Queue`; нові зміни `QueueAdded(QueueId)`, `QueueRemoved(QueueId)`.
  - `Compare`: підчерги зіставляються за `QueueId`; для спільних — правила етапу 2; для доданої / прибраної — лише `QueueAdded` / `QueueRemoved`, без змін її днів. Порядок: `QueueRemoved` (у порядку старого знімка), `QueueAdded` (у порядку нового), далі зміни спільних підчерг у порядку нового знімка, у межах підчерги — як на етапі 2; `AddressOutageChanged` останнім. Виняток «різні `Queue`» прибирається.
- Порт в `Core/Application`: `IScheduleSource.GetAsync(CancellationToken)` → `SourceResult`: `Ok(Snapshot)`, `Blocked` (WAF), `ScheduleMissing` (графік відсутній: на сторінці немає `DisconSchedule.fact`), `Failed(string Reason)`. `Reason` — код без даних (`house_missing`, `no_queues`, `queue_missing`, `bad_hour_value`, `bad_date`…).
- `DtekOptions` (секція `Dtek`, валідація на старті): `AddressForm` — urlencoded-тіло `getHomeNum` (місто й вулиця, без `updateFact`); `House` — ключ будинку точно як у базі ДТЕК. Обидва обов'язкові; значення лише з Secrets / `.env`.
- Чисті парсери в `Infrastructure/Dtek`, без браузера:
  - відповідь адреси → будинок за `House`: підчерги з `sub_type_reason` у їхньому порядку; відключення: `sub_type`, `start_date`, `end_date` усі порожні → немає; інакше `AddressOutage(Type = type, Reason = sub_type, Start, End)`, дати — `HH:mm dd.MM.yyyy`, порожній `end_date` → `End = null`;
  - `fact` → `QueueSchedule` для кожної підчерги будинку: ключі днів — unix-час, у `DateOnly` за `Europe/Kyiv`; `today` — сьогодні; завтра — день `today` + 1, інших днів не беремо; `update` (`dd.MM.yyyy HH:mm`) → `UpdatedAt`;
  - WAF: HTML без `DisconSchedule`, але з `incapsula|imperva` → `Blocked` (як у spike).
- `DtekScheduleSource`: Chromium headless, `/ua/shutdowns`, очікування `fact`, запит адреси в контексті сторінки (cookie + CSRF), далі парсери. Повтори — `AdapterResilience`, лише для винятків Playwright / мережі; `Blocked`, `ScheduleMissing`, `Failed` не повторюються.
- Зайві ресурси сторінки блокуються за `Dtek/AGENTS.md`; перевірка — один запуск живого тесту; якщо він дає `Blocked` чи `ScheduleMissing`, блокування прибирається.
- Options `Resilience` за `configuration.md` (валідація на старті): `AdapterResilience` бере з них усі значення замість констант і додає circuit breaker і ліміт звернень; `BlockedPause` лише читається (використовує етап 7).
- Таймаути сторінки й графіка — у Options `Dtek` (`PageTimeout`, `FactTimeout`) за `configuration.md`; при старті перевіряється, що кожен менший за `Resilience:AttemptTimeout`.
- `appsettings.json` перелічує всі налаштування, крім секретів, зі значеннями за замовчуванням; класи Options їх не дублюють.
- `AddDtek(config)`: Options і джерело.
- `Dockerfile` застосунку: збірка на `sdk:10.0.400` (тег SDK дорівнює `global.json`: плаваючий `sdk:10.0` відстає), фінальний образ — `mcr.microsoft.com/playwright/dotnet` з тегом версії пакета `Microsoft.Playwright`; `compose.yaml` у корені — запуск застосунку (`notifier`), живого тесту з `.env` (`live-test`) і офлайн-тестів браузера (`offline-test`).
- Тести:
  - Domain — нові правила й інваріанти нижче;
  - парсери — на `schedule.json` і вигаданій відповіді адреси `address.json` (вигадані будинки з ключами на кшталт `22/а`, `22А,24`, `б/н`; нуль, одна, дві підчерги; є / немає відключення);
  - живий тест (`Explicit`) — справжній сайт з `.env`, перевіряє лише вид результату (`Ok`, підчерг ≥ 1) і нічого не виводить; у CI не запускається;
  - офлайн-тести браузерного коду (`Explicit`, у Playwright-образі) на записі сторінки ДТЕК `shutdowns.html`: запис зібрано з локальної копії stage 0 без нових звернень до сайту, з заглушкою замість зовнішнього скрипта, що оголошує `DisconSchedule`; відповідь за адресою підміняється `address.json`.

Не входить: сценарій, правило «графік відсутній 30 хв поспіль → поломка» і повідомлення про зміну підчерги (етап 4); вигляд повідомлення, зокрема «графіки не більше двох підчерг + перелік усіх» і примітка про екстрені відключення (етап 5); стан (етап 6); workflow, публікація образу і пауза між запусками після `Blocked` (етап 7); поля `voluntarily`, `cek`; кілька адрес.

## Інваріанти етапу 2 — лишаються

- C1. Склейка в інтервали, `IntervalAt`, рівно 24 години в дні — без змін.
- C2. Дні зіставляються за датою; правила `DayPublished` / `DayWithdrawn` і минулих днів — без змін.
- C3. Порівнюються лише інтервали `Off`; правила `OutageAdded` / `OutageRemoved` / `OutageChanged`, `Previous` для розщеплення і злиття — без змін.
- C4. `Compare` чистий і не знає «зараз»; змінився лише `UpdatedAt` → змін немає.

Перевірка: тести етапу 2 лишаються зеленими; у них змінюється лише побудова знімків.

## Граничні випадки

- Сторінка WAF → `Blocked`, без повторів.
- Сторінка без `fact` → `ScheduleMissing`. Графік є, але відключень у ньому немає → звичайний `Ok`.
- `result` хибний або `House` немає в `data` → `Failed`: невідома адреса ≠ «відключення немає», інакше диф дасть хибну зміну.
- У будинку нуль підчерг → `Failed` (`no_queues`).
- Підчерги будинку немає у `fact`, у дні не 24 години, невідоме значення години, немає дня `today` → `Failed`.
- Дата не в форматі `HH:mm dd.MM.yyyy` або порожній `start_date` при наявному відключенні → `Failed` (`bad_date`); у лог (Warning) — лише сам рядок дати, без будинку, вулиці й підчерги, щоб розібрати новий формат.
- Відповідь `POST /ua/ajax` не JSON: з `incapsula|imperva` → `Blocked`, інакше → `Failed` (`address_unreadable`).
- Кінець відключення наступного дня — звичайний випадок.
- Немає завтрашнього дня → `Tomorrow = null` у всіх підчерг.
- Підчерга будинку змінилася → `QueueRemoved` + `QueueAdded`.
- Розірваний circuit breaker або вичерпаний ліміт звернень → `Failed` (`circuit_open` / `rate_limited`).
- Виняток Playwright / таймаут після повторів → `Failed`; у лог — тип винятку без тексту (у тексті може бути тіло запиту з адресою).
- Перехід на літній / зимовий час: ключ дня — опівніч за Києвом, перетворення через `TimeZoneInfo`, не `+86400`; `tzdata` в образі є.

## Готово, коли

- Усі пункти «Входить» і граничні випадки покриті тестами; `dotnet build` без попереджень, `dotnet test` зелений — локально і в CI.
- Живий тест локально: `Ok`.
- `docker compose run --rm --build notifier` збирає образ і завершується з кодом 0.
- Адреса, ключ будинку й підчерги не потрапляють у лог, `Reason`, фікстури чи назви тестів.

## Ручні кроки власника

- `.env` у корені: тіло адреси (без `updateFact`) і ключ будинку; ключ — з відповіді за адресою, агент проведе.
- Ті самі значення в GitHub Secrets — до етапу 7.

## Вже зроблено

- Формат дат перевірено на живих даних (2026-12-10, 13 випадкових вулиць Одеси, без адреси власника): `HH:mm dd.MM.yyyy`, кінець буває наступного дня; `type` `1` — планові ремонти, `2` — причина в `sub_type`.
- Domain на кілька підчерг, порт `SourceResult`, парсери адреси, `fact` і WAF, `DtekScheduleSource`, `AddDtek(config)`, `DtekOptions` (`PageTimeout`, `FactTimeout`), секція `Resilience` (повтори, circuit breaker, ліміт звернень), блокування зайвих ресурсів, `TimeProvider` у `CheckRunner` і `AdapterResilience`, значення за замовчуванням в `appsettings.json`.
- Живий тест (2026-12-10): `Ok`, один запуск з блокуванням ресурсів, без `Blocked` і `ScheduleMissing`.
- Офлайн-тести браузера: `docker compose run --rm --build offline-test`, 5 з 5.
- Телеметрія Polly для адаптера вимкнена, `RawPage.ToString` не показує вміст: інакше результат спроби з відповіддю за адресою потрапляє в лог.
