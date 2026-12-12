# 6. Сховище стану

Складність: середня

## Мета

`CheckState` переживає запуск: зберігається зашифрованим у змінній репозиторію GitHub замість заглушки в пам'яті, без комітів.

## Межі

### Структура

Шар `Infrastructure/State` лишається; підтека `GitHub/` лише групує файли:

```
Infrastructure/State/
├─ AGENTS.md, CLAUDE.md
├─ DependencyInjection.cs AddState(config): State:Enabled → GitHubVariableStateStore, інакше InMemoryStateStore
├─ StateOptions.cs        Enabled, Key
├─ StateCodec.cs          CheckState ↔ рядок: JSON і шифрування
├─ InMemoryStateStore.cs  коли State:Enabled = false
└─ GitHub/                GitHubStateOptions, GitHubVariableStateStore
```

| Частина | Знає | Не знає |
|---|---|---|
| `StateCodec` | формат JSON, версію, шифрування | де зберігається рядок |
| `GitHub` | REST API змінних, PAT | формат і шифрування (лише викликає `StateCodec`) |

### Входить

- Конфігурація. Назви однакові в `.env`, GitHub Secrets і коді; GitHub забороняє префікс `GITHUB_` на початку назви, тож усе під `State`:

  | Ключ | Що | Звідки |
  |---|---|---|
  | `State__Enabled` | зберігати стан між запусками; `false` → у пам'яті | `appsettings.json` (`false`), `.env` |
  | `State__Key` | ключ AES-GCM: 32 байти, base64 | `.env` / Secrets |
  | `State__GitHub__Repository` | `<owner>/<repo>` | `.env` / Secrets |
  | `State__GitHub__PAT` | fine-grained PAT: лише цей репозиторій, «Variables: Read and write» | `.env` / Secrets |
  | `State:GitHub:Variable` | назва змінної, `STATE` | `appsettings.json` |

  Валідація на старті, лише при `Enabled`: `Key` — base64 рівно 32 байтів; `Repository` — `^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$` (іде в шлях URL); `PAT` не порожній; `Variable` — за правилами назв GitHub (`[A-Za-z0-9_]`, не з цифри й не з `GITHUB_`). При `Enabled=false` жоден із цих ключів не потрібен.
- `StateCodec`:
  - JSON через DTO у шарі `State` з полем версії (`1`); у Domain атрибутів серіалізації немає; DTO стану й відповіді GitHub (`value`) — з `required` і `RespectNullableAnnotations = true`: відсутнє поле чи `null` у полі без `?` → `JsonException` → «не читається» ще до конструкторів Domain; поля, де `null` має зміст (`LastSnapshot`, `FailingSince`, `Tomorrow`, `AddressOutage`, `End`), — `required` з `?`; читання йде через конструктори Domain, їхня валідація діє. Enum (`HourSlot`) — назвами; невідома назва чи число → «не читається» (числа стандартний конвертер пропускає — заборонити явно).
  - AES-GCM (`System.Security.Cryptography.AesGcm`): ключ `State:Key`, випадковий nonce 12 байт на кожен запис, тег 16 байт; значення змінної — base64(nonce ‖ шифротекст ‖ тег).
  - Значення не читається (не base64, тег не сходиться — інший ключ, не JSON, невідома версія, відсутнє поле чи `null` у полі без `?`, Domain відхилив дані) → `LoadAsync` повертає `null` і пише попередження в лог без подробиць і без значення. Стан перезапишеться після наступного успішного надсилання.
- `GitHubVariableStateStore : IStateStore`:
  - `HttpClient` з `IHttpClientFactory` (іменований клієнт модуля), без Octokit: запитів три. Базова адреса `https://api.github.com`; заголовки `Authorization: Bearer <PAT>`, `Accept: application/vnd.github+json`, `X-GitHub-Api-Version: 2022-11-28`, `User-Agent: OutageWatch` (без нього GitHub відхиляє запит).
  - `LoadAsync`: `GET /repos/{Repository}/actions/variables/{Variable}` → 200: поле `value` у `StateCodec`; 404 → `null`. Відповідь 200 не розбирається (`JsonException`, зокрема без `value`) → `null` і те саме попередження, що в `StateCodec`.
  - `SaveAsync`: `PATCH /repos/{Repository}/actions/variables/{Variable}` з `{ "name", "value" }` → 204; 404 → `POST /repos/{Repository}/actions/variables` → 201.
  - Повтори — власний іменований конвеєр через `AddAdapterResilience` з Options `Resilience`, телеметрія Polly вимкнена, як у ДТЕК і Telegram. Конвеєр огортає кожен запит окремо (`GET`, `PATCH`, `POST`); статуси класифікує сам адаптер, як `TelegramNotifier.IsRetryable`: відповідь 5xx усередині конвеєра стає `HttpRequestException` зі `StatusCode`, бо `HttpClient` сам виняток на статус не кидає. Повторюються мережа (`HttpRequestException` без статусу), код ≥ 500 і таймаут спроби (`TimeoutRejectedException`), як у Telegram. Після повторів, на будь-який інший код (401, 403, 422…) і на розрив чи ліміт Polly — виняток → код 1: збої порту — винятки.
  - Лог: лише дія й результат; без значення, PAT і ключа. Стандартне логування `HttpClient` лишається: PAT у заголовку, не в URL.
  - Видалення змінної в робочому коді немає.
- Контекст:
  - `State/AGENTS.md`: структура, формат, «видалення немає», `HttpClient` без Octokit; старі назви замінити (`RepoVariableStateStore` → `GitHubVariableStateStore`, `STATE_KEY` → `State__Key`, PAT — `State__GitHub__PAT`); рядок про неузгоджений механізм прибрати.
  - ADR не потрібен (рішення власника): ADR 0006 не змінюється, а стандартний `HttpClient` замість бібліотеки — вибір за замовчуванням; досить рядка в `State/AGENTS.md`.
  - `architecture.md`: рядок шару `Infrastructure/State`.
  - `configuration.md`: секція `State`; винятки GitHub API в «Exit codes».
  - `appsettings.json`: `State:Enabled` = `false`, `State:GitHub:Variable` = `STATE`.
  - `.env.example` і `compose.yaml`: ключі `State__…`. У `.env.example` — однорядковий коментар біля `State__GitHub__PAT` (які права) і `State__Key` (32 випадкові байти base64 і команда PowerShell, що їх генерує), щоб розробник не шукав пояснень деінде.
  - `tests/OutageWatch.Tests/AGENTS.md`: правило живого тесту стану й перевірена команда його запуску; виняток — офлайн-тести сховища GitHub на прикладах документації, не на записі живого виклику (відступ від `.claude/rules/dotnet/tests.md`).
  - `roadmap.md`, ручний крок етапу 7: у GitHub Secrets — `State__Key`, `State__GitHub__PAT` (секрет spike `STATE_PAT` видалити); як передати `State__GitHub__Repository`, вирішує етап 7.
- Тести:
  - `StateCodec`: туди-назад для `CheckState` без знімка, зі знімком на два дні з `AddressOutage`, з `FailingSince` / `Alerted`; два записи того самого стану дають різні значення (новий nonce); `null` для кожного випадку «не читається».
  - `GitHubVariableStateStore` офлайн, на `HttpMessageHandler`: 200 → стан; 404 → `null`; `PATCH` 204; `PATCH` 404 → `POST` 201; мережа, 5xx і таймаут → повтор → виняток; 401 → виняток без повтору; шляхи, методи й заголовки запитів; скасування → `OperationCanceledException`; PAT, ключ і значення не потрапляють у лог (перехоплений логер). Відповіді — за прикладами документації GitHub (читається лише `value`; `PATCH` і `POST` тіла не мають), запису живого виклику немає — навмисний відступ від `.claude/rules/dotnet/tests.md` (рішення власника): читається одне поле, решта відповідей без тіла, справжній формат перевіряє живий тест.
  - Options: кожне правило валідації; при `Enabled=false` ключі не потрібні.
  - `AddState`: `Enabled` → `GitHubVariableStateStore`, інакше `InMemoryStateStore`; хост збирається, тест captive dependencies зелений.
  - Живий тест — один, `[Fact(Explicit = true)]`, трейт `GitHub=live`:
    - працює лише зі змінною `STATE_LIVE_TEST`: назва — константа в тесті, `State:GitHub:Variable` з конфігу не читається; ключ тест генерує сам; PAT і репозиторій — з `.env`; без повторів (`Resilience:Attempts=1`);
    - кроки: читання відсутньої змінної → `null`; запис створює змінну; читання повертає той самий стан; повторний запис оновлює; читання повертає оновлений стан;
    - наприкінці, і коли тест упав, видаляє свою змінну власним запитом тесту;
    - читається як сценарій: кроки йдуть по черзі й названі, як у живому тесті Telegram.

### Не входить

Справжня `STATE` і справжній ключ (уперше — запуск етапу 7); workflow, Secrets у GitHub, `concurrency` (етап 7); rate limit GitHub (429 і вторинні ліміти: до 3 запитів за запуск, 12 запусків на годину, ліміт PAT — 5000 на годину); значення понад ліміт змінної 48 KB (GitHub поверне 422 → код 1, видно; знімок — кілька KB); повтор `POST` після таймауту, коли перша спроба вже створила змінну (409 → код 1; наступний запуск піде через `PATCH`); ротація ключа (новий ключ → «не читається»); інші сховища й хостинги; локальне сховище у файлі.

## Граничні випадки

- Перший запуск: змінної немає → 404 → `null` → повний графік → `POST`.
- Змінна є, але порожня чи не читається → `null`, попередження; перезапис після успішного надсилання.
- `State:Enabled=false` → стан у пам'яті, кожен запуск перший; GitHub не викликається.
- PAT прострочений чи відкликаний → 401 на `GET` → виняток до будь-якого надсилання → код 1.
- Неправильний `State:GitHub:Repository` чи PAT без доступу до нього → GitHub відповідає 404 на все, як на відсутню змінну → кожен запуск надсилає повний графік і падає на збереженні з кодом 1. Не розрізняємо (рішення власника): видно з першого запуску, а до етапу 7 це ловить живий тест з тими самими PAT і репозиторієм.
- Збій `SaveAsync` після успішного надсилання → виняток → код 1; наступний запуск надішле те саме ще раз (ідемпотентність етапу 4 не змінюється).
- `STATE_LIVE_TEST` лишилася після впалого живого тесту → тест спершу її видаляє.

## Готово, коли

- Усі пункти «Входить» і граничні випадки покриті тестами; `dotnet build` без попереджень, `dotnet test` зелений — локально і в CI.
- `docker compose run --rm --build notifier` з `State__Enabled=false` → код 0, поведінка як до етапу.
- Стоп-точка: все вище виконано → «готово до перевірки», виконавець чекає власника й етап не закриває.
- Ручні кроки власника — одним заходом після стоп-точки: у `.env` перейменувати `STATE_PAT` на `State__GitHub__PAT`, додати `State__GitHub__Repository`, згенерувати `State__Key` командою з `.env.example`.
- Після ручних кроків виконавець і власник:
  - живий тест зелений; `STATE_LIVE_TEST` після нього немає; `STATE` не з'явилася;
  - повний вивід запуску живого тесту (`--output Detailed`) прочитано: у ньому немає PAT, ключа й значення. Логів хоста тест не показує, тож вміст логів сховища, зокрема `HttpClient`, перевіряє лише офлайн-тест з перехопленим логером; логи застосунку з реальним GitHub вперше видно на етапі 7.

## Вже зроблено

- Виконано все до стоп-точки: `StateOptions` і `GitHubStateOptions` із валідацією лише при `Enabled`, `StateCodec` (DTO з версією, AES-GCM), `GitHubVariableStateStore` (`GET`/`PATCH`/`POST`, конвеєр `state-github`), `AddState(config)`, `appsettings.json`, `.env.example`, `compose.yaml`, контекст (`State/AGENTS.md`, `architecture.md`, `configuration.md`, `tests/OutageWatch.Tests/AGENTS.md`, `roadmap.md`), тести: кодек, Options, сховище офлайн, `AddState`, captive dependencies, живий `[Fact(Explicit = true)]`.
- `CollectingLogger` з тестів Telegram винесено в `TestSupport`, бо він потрібен і тестам стану.
- `docker compose run --rm --build notifier` з `State__Enabled=false` → код 0, у лозі `Source result: Ok`.
- Після ручних кроків живий тест зелений; `STATE_LIVE_TEST` і `STATE` у репозиторії відсутні (перевірено списком змінних через API); повний вивід живого тесту — 11 рядків, без секретів.
- Ризики `roadmap.md`: жоден не стосується стану, тож жоден не підтверджено й не відпав; чи рахує GitHub запис змінної як активність репозиторію (ризик 60 днів), не перевірялось.
