# 12. Адреса двома налаштуваннями

Складність: низька

## Мета

Замість секрету `Dtek__AddressForm` (готове urlencoded-тіло запиту `getHomeNum`) — два секрети з самими даними: `Dtek__City` і `Dtek__Street`. Тіло запиту збирає код адаптера ДТЕК; поведінка застосунку не змінюється.

## Як виконувати

- Виконавець — одна сесія на Sonnet, effort medium, без субагентів.
- Один коміт на всю зміну коду, тестів і конфігів (окремі коміти не зберуться поодинці); spec — окремим комітом, уже зроблено.
- Якщо правка не збирається або падає тест за 2–3 спроби — зупинитися й написати власникові.

## Межі

Шлях `Dtek/` нижче — `src/OutageWatch.Notifier/Infrastructure/Dtek/`, `Tests/` — `tests/OutageWatch.Tests/`.

### Входить

- `Dtek/DtekOptions.cs`:
  - замість `AddressForm` — `City` і `Street` (`string?`), docstring кожного: значення точно як у підказках сайту ДТЕК (`City` — населений пункт, `Street` — вулиця);
  - валідатор: кожне з `City`, `Street` порожнє чи з пробілів → `Required(...)` для нього; значення в текст помилки не потрапляють.
- `Dtek/AddressRequest.cs` (новий), `internal static class AddressRequest` з `public static string Body(string city, string street)`: тіло `getHomeNum` — пари `method=getHomeNum`, `data[0][name]=city`, `data[0][value]=<city>`, `data[1][name]=street`, `data[1][value]=<street>` у цьому порядку, ключ і значення кожної кодує `WebUtility.UrlEncode`, пари через `&`. Значення беруться дослівно, без обрізання пробілів. Без `updateFact` і номера будинку.
- `Dtek/ScheduleSource.cs`, `ReadPageAsync`: `FetchAddressAsync` отримує `AddressRequest.Body(options.Value.City!, options.Value.Street!)` замість `AddressForm!`; JS-частина `FetchAddressAsync` не змінюється.
- `Dtek/AGENTS.md`, пункт «Address outages»: «Body from Options `AddressForm`:» → «Body built by `AddressRequest` from Options `City` and `Street`:»; решта пункту як є.
- Тести:
  - `Tests/Infrastructure/Dtek/AddressRequestTests.cs` (новий): `Body("с. Вигадане", "вул. Тестова")` дорівнює рівно `method=getHomeNum&data%5B0%5D%5Bname%5D=city&data%5B0%5D%5Bvalue%5D=%D1%81.+%D0%92%D0%B8%D0%B3%D0%B0%D0%B4%D0%B0%D0%BD%D0%B5&data%5B1%5D%5Bname%5D=street&data%5B1%5D%5Bvalue%5D=%D0%B2%D1%83%D0%BB.+%D0%A2%D0%B5%D1%81%D1%82%D0%BE%D0%B2%D0%B0`.
  - `DtekOptionsTests`: `OptionsWith` задає `City` і `Street` замість `AddressForm`; нова теорія — `City` чи `Street` порожнє / з пробілів → єдина помилка з `Dtek:City` чи `Dtek:Street` відповідно.
  - `NotifierHostTests`: `Build_DtekSettingsMissing_ReportsEverySetting` очікує `Dtek:City`, `Dtek:Street`, `Dtek:House`; `Build_DtekHouseMissing_ReportsSettingWithoutValues` передає `City` і `Street` вигаданими значеннями й перевіряє, що жодне з них не в `ex.Message`; спільний хелпер аргументів — `City` і `Street` замість `AddressForm`.
  - `ScheduleSourceLiveTests`: читає з `.env` `Dtek__City`, `Dtek__Street`, `Dtek__House` і передає `--Dtek:City`, `--Dtek:Street`, `--Dtek:House`.
  - Решта місць із `--Dtek:AddressForm=…` (`ScheduleSourceOfflineTests`, `Messengers/DependencyInjectionTests`, `TelegramNotifierTests`, `TelegramNotifierLiveTests`, `State/DependencyInjectionTests`, `GitHubVariableStateStoreTests`, `GitHubVariableStateStoreLiveTests`) — `--Dtek:City=made-up` і `--Dtek:Street=made-up` замість нього.
  - Ідентифікатори тестів з `AddressForm` у назві (константи `AddressForm` у `DtekOptionsTests` і `ScheduleSourceOfflineTests`, `DtekAddressFormValue` у `NotifierHostTests`, `AddressFormKey` у `ScheduleSourceLiveTests`) замінюються парами для `City` і `Street`.
  - `Tests/README.md`, рядок «ДТЕК (браузер)»: `Dtek__AddressForm` → `Dtek__City`, `Dtek__Street`.
- Конфіги — `Dtek__AddressForm` замінюється на `Dtek__City` і `Dtek__Street` у тому самому місці й порядку:
  - `.env.example`: рядки `Dtek__City=`, `Dtek__Street=` з коментарем над ними `# city and street exactly as in DTEK's address suggestions`;
  - `.github/workflows/check.yml`: `-e Dtek__City -e Dtek__Street`; у `env:` — `Dtek__City: ${{ secrets.Dtek__City }}`, `Dtek__Street: ${{ secrets.Dtek__Street }}`;
  - `compose.yaml` (коментар у першому рядку й `environment`), `compose.test.yaml` (`environment` сервісу `live-test`).
- `context/configuration.md`:
  - «ДТЕК»: `` `AddressForm` (тіло запиту за адресою) `` → `` `City` і `Street` (населений пункт і вулиця точно як у підказках сайту ДТЕК; тіло запиту збирає код) ``; «обидва обов'язкові» → «усі три обов'язкові»; у переліку змінних оточення — `Dtek__City`, `Dtek__Street`, `Dtek__House`.
  - «Workflow `check.yml`»: у переліку із Secrets `Dtek__AddressForm` → `Dtek__City`, `Dtek__Street`.

### Не входить

- Префікси для `City` і `Street` на кшталт `house:`: значення не короткі й не трапляються в публічному тексті логів; це перевіряється за логом першого запуску (нижче).
- Перевірка формату значень (`с.` / `м.`, `вул.`): невідповідна назва дає відповідь без будинку → наявний `Failed(house_missing)`.
- Специфікації злитих етапів не змінюються.
- `.claude/worktrees/` — чужі робочі копії, не чіпати.

## Граничні випадки

- `City` чи `Street` відсутнє або з пробілів → застосунок не стартує, помилка називає налаштування без значень (як для `House`).
- Значення з `&`, `=`, `+`, апострофом чи кирилицею → закодовані `WebUtility.UrlEncode`, сервер отримує їх дослівно.

## Готово, коли

- Усе з «Входить» виконано; `dotnet build OutageWatch.slnx` без попереджень, `dotnet test --solution OutageWatch.slnx` зелений — локально і в CI.
- Поза `context/features/` і `.claude/worktrees/` немає `AddressForm` (`git grep AddressForm`).
- Стоп-точка: усе вище виконано → «готово до перевірки», виконавець чекає власника й етап не закриває.
- Ручні кроки власника — одним заходом після стоп-точки:
  - у локальному `.env` замінити `Dtek__AddressForm` на `Dtek__City` і `Dtek__Street`; виконавець запускає `docker compose -f compose.test.yaml run --rm --build live-test` — зелений;
  - після злиття: у GitHub Secrets створити `Dtek__City`, `Dtek__Street`, видалити `Dtek__AddressForm`; один ручний запуск `check` (`workflow_dispatch`) — зелений, у лозі `***` лише в блоках `env:`.

## Вже зроблено

- Гілка `feature/12-address-settings`, цей spec (окремий коміт); перевірка spec — без блокерів.
- Код, тести й конфіги зі «Входить» — одним комітом; `dotnet build` без попереджень, `dotnet test` зелений локально (445 тестів, 8 `Explicit` пропущено); `git grep AddressForm` поза `context/features/` порожній.
- Живий тест `live-test` на справжньому сайті — зелений; повний запуск `notifier` з Telegram — код виходу 0, `CurrentSchedule sent`.
- PR злито; у GitHub Secrets створено `Dtek__City`, `Dtek__Street`, `Dtek__AddressForm` видалено.
- Перший ручний `check` — червоний: образ `image` ще не зібрався й запуск узяв старий (`Dtek:AddressForm is required`); повторний запуск — зелений, у лозі `***` лише в блоках `env:` (за логом власника).
- Етап закрито: інших файлів `context/` чи ADR зміна не потребує.
