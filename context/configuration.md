# Конфігурація, стійкість, exit codes

- **Рівні:** як у `.claude/rules/dotnet/composition.md`; змінні оточення в Actions — з GitHub Secrets.
- **ДТЕК:** секція `Dtek`: `Url` (сторінка з графіком, абсолютна `https`; за замовчуванням у `appsettings.json`, не секрет), `AddressForm` (тіло запиту за адресою), `House` (ключ будинку як у базі ДТЕК); обидва обов'язкові, лише з Secrets / `.env`. `PageTimeout` 15 с, `FactTimeout` 8 с — кожен менший за `Resilience:AttemptTimeout`. У змінних оточення й `.env` — `Dtek__AddressForm`, `Dtek__House`; `compose.yaml` читає `.env` у корені.
- **Значення за замовчуванням:** лише в `appsettings.json` — там усі налаштування, крім секретів; класи Options їх не дублюють.
- **Графік:** секція `Schedule`: `TimeZone` (`Europe/Kyiv`) — пояс, у якому ДТЕК публікує графік; обов'язкова, пояс має існувати.
- **Здоров'я:** секція `Health`: `AlertAfter` 30 хв — як довго тимчасовий збій (`Blocked`, `ScheduleMissing`, `Unavailable`) триває до повідомлення; більше нуля. `Failed` повідомляється одразу.
- **Telegram:** прапорець `Enabled` (надсилати чи ні).
- **Стійкість:** секція `Resilience` — єдина точка налаштування; з неї одне розширення `ResiliencePipelineBuilder` будує конвеєр кожного адаптера. Значення за замовчуванням: `Attempts` 3, `RetryDelay` 2 с (з джитером), `AttemptTimeout` 30 с; circuit breaker — `BreakerFailures` 3 збої поспіль → розрив до кінця запуску; `MaxRequestsPerRun` 10 звернень адаптера за запуск; `BlockedPause` 30 хв — пауза між запусками після `Blocked`. Повторюються лише винятки (мережа, Playwright); `Blocked`, `ScheduleMissing`, `Unavailable` і `Failed` джерела — без повторів.
- **Поломки:** повідомлення в Telegram (якщо увімкнено). Тимчасові (`Unavailable`): `browser_failed`, `circuit_open`, `rate_limited`, `address_unreadable`, `address_rejected`; постійні (`Failed`): решта кодів таблиці в `Infrastructure/Dtek/DtekFailure.cs`.
- **Exit codes:** ненульовий код (червоний запуск і лист від GitHub) лише при необробленому винятку чи некоректній конфігурації. Усі передбачувані збої (WAF, помилка Telegram після повторів, перевірка не вклалася в таймаут запуску) → код 0 і запис у лог.

