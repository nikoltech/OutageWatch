# 7. Запуск за розкладом

Складність: середня

## Мета

Бот працює сам: образ збирається в GHCR при зміні коду, workflow запускає його за розкладом раз на 5 хв 06:00–23:00 (Europe/Kyiv) зі справжніми ДТЕК, Telegram і станом. Після `Blocked` застосунок робить паузу, не звертаючись до ДТЕК.

## Межі

### Входить

- Принцип (рішення власника): застосунок не залежить від GitHub. Специфіка GitHub — лише у workflow і в адаптері `IStateStore`; GitHub — тимчасовий хостинг (ADR 0001).
- Пауза після `Blocked` у застосунку, через стан (рішення власника; варіант у workflow відхилено, див. ADR нижче):
  - `CheckState` — останній параметр `DateTimeOffset? BlockedAt = null`: момент останнього результату `Blocked`; `null` після будь-якого іншого результату. Наявні виклики конструктора не змінюються. Інваріант: `BlockedAt` лише разом із `FailingSince` (інакше `ArgumentException`, так само як перевірка `Alerted`).
  - `CheckScheduleUseCase`: після `LoadAsync`, якщо `BlockedAt` задано і `зараз − BlockedAt < Health:BlockedPause`, джерело не викликається, повідомлень немає, стан не зберігається; у лог — `Information` «Source paused after Blocked» з моментом кінця паузи; запуск завершується як звичайний (код 0). Інакше — як досі; новий стан отримує `BlockedAt = зараз` при `Blocked`, `null` при іншому результаті; зміна `BlockedAt` входить у перевірку «стан змінився».
  - Налаштування переїжджає: `Resilience:BlockedPause` → `Health:BlockedPause` (`HealthOptions`, Core), 30 хв в `appsettings.json`; валідація — не від'ємне; `0` — без паузи. З `ResilienceOptions`, його валідатора й тестів — прибрати.
  - `StateCodec`: DTO версії `2` з полем `BlockedAt` (`required`, `?`); значення версії `1` — «не читається» (`null`, як будь-яка невідома версія). Міграції немає: змінної `STATE` у репозиторії ще немає.
- Образ — `.github/workflows/image.yml`:
  - Тригери: `push` у `main` зі змінами в `src/**`, `global.json`, `BannedSymbols.txt`, `.dockerignore` чи самому `image.yml`; `workflow_dispatch`. `tests/**` у фільтрі немає навмисно: `Dockerfile` відновлює тестовий проєкт, але ціль `final` його не містить.
  - Збирає `src/OutageWatch.Notifier/Dockerfile` з кореня репо, ціль `final`, і публікує `ghcr.io/nikoltech/outagewatch` з тегами `latest` і SHA коміту та міткою `org.opencontainers.image.source=https://github.com/${{ github.repository }}` (прив'язує пакет до репозиторію, щоб `check.yml` стягував його з `GITHUB_TOKEN`). Назва образу — літерал (GHCR вимагає нижній регістр, а вирази GitHub не вміють його змінити; назва репо публічна).
  - `permissions`: `contents: read`, `packages: write`; вхід у GHCR — `GITHUB_TOKEN`. Дії — офіційні `docker/login-action`, `docker/build-push-action`; вони й `actions/*` у `ci.yml` закріплені за повним SHA коміту з версією в коментарі (`.claude/rules/ci.md`).
- Перевірка — `.github/workflows/check.yml`:
  - Тригери: `schedule` (`cron: '*/5 6-22 * * *'` і `cron: '0 23 * * *'`, обидва з `timezone: Europe/Kyiv`), `workflow_dispatch`.
  - Без `container:` і без дій (ADR 0009): кроки `docker login ghcr.io` (токен — `GITHUB_TOKEN` через `env`, `--password-stdin`), `docker pull --quiet ghcr.io/nikoltech/outagewatch:latest`, `docker run --rm -e …` цього образу — діють `ENTRYPOINT` і `WORKDIR /app` образу. `permissions`: лише `packages: read`.
  - `concurrency`: одна група `check`, `cancel-in-progress: false` — запущена перевірка доходить до кінця, GitHub тримає в черзі не більше однієї.
  - `timeout-minutes: 10` (`Run:Timeout` 5 хв + завантаження образу).
  - Змінні оточення кроку: `Telegram__Enabled: true`, `State__Enabled: true`, `State__GitHub__Repository: ${{ github.repository }}`; із Secrets — `Dtek__AddressForm`, `Dtek__House`, `Telegram__BotToken`, `Telegram__ChatId`, `State__Key`, `State__GitHub__PAT`. Назви секретів у GitHub такі самі, як ключі (без регістру).
- `appsettings.json`: `Logging:LogLevel:System.Net.Http.HttpClient` = `Warning` (ADR 0009).
- Spike `00-feasibility` (код, `compose.yaml`, workflow) читає секрети за новими назвами `Dtek__AddressForm`, `State__GitHub__PAT`.
- Перевірка до злиття (рішення власника; `workflow_dispatch` бачить лише workflow з `main`): тимчасовий тригер `push` на гілку `feature/07-deploy` в обох workflow; образ з гілки публікується з тими самими тегами. Тригер у `check.yml` додається пушем після того, як `image.yml` уперше опублікував образ (інакше перша перевірка стартує без образу). Останній коміт етапу тригер прибирає.
- ADR `0009-architecture.md` («Ухвалено», розширений формат) і рядок в `docs/adr/index.md` — рішення про архітектуру, що діють у коді:
  - застосунок не залежить від GitHub (принцип вище);
  - пауза після `Blocked` у застосунку через стан; розглянуто й відхилено: паузу у workflow за позначками попередніх запусків (скрипт на API GitHub без тестів, логіка розірвана між C# і YAML);
  - джерело повертає `SourceResult`, а не виняток;
  - момент — лише з `TimeProvider`, заборона годинника й поясу машини в збірці (`BannedApiAnalyzers`, `BannedSymbols.txt`);
  - захист сервісу ДТЕК: блокування зайвих ресурсів сторінки, circuit breaker і ліміт звернень за запуск, без обходу WAF;
  - телеметрія Polly вимкнена в адаптерах (приватність);
  - значення за замовчуванням лише в `appsettings.json`;
  - один метод збирання хоста для `Program.cs` і тестів;
  - SDK закріплений у `global.json` (`rollForward: latestPatch`), CI читає його, тег SDK у `Dockerfile` з ним збігається;
  - браузерні тести офлайн на записі сторінки; живий тест — один на адаптер, лише `Explicit`;
  - workflow за розкладом не використовує дій і `container:`; логи `HttpClient` вимкнено (`Warning`): у публічному лозі відомий текст (SHA дій, ідентифікатори шарів, змінні образу, URL) поряд із маскуванням коротких секретів відновлює їхнє значення.
- Контекст:
  - `configuration.md`: `BlockedPause` — у «Здоров'я», з «Стійкість» прибрати; рядок про workflow: які ключі задає `check.yml`, які приходять із Secrets.
  - `Core/Application/AGENTS.md`: поле `BlockedAt` в описі `IStateStore` і правило паузи в «Use case».
  - `Infrastructure/State/AGENTS.md`: поле `BlockedAt` і версія формату `2`.
  - `architecture.md`: у дереві — `.github/workflows/` (`ci.yml`, `image.yml`, `check.yml`); абзац «Майбутня структура» більше не обіцяє `check.yml`.
  - `roadmap.md`: пункт 7 — посилання на цей spec замість переліку; heartbeat і захист від 60 днів неактивності — у «Відкриті питання» з рішенням «не робимо» (рішення власника: про зупинку розкладу нагадує календар раз на 50 днів).
  - `compose.yaml` і `.env.example` не змінюються.
- Тести:
  - `CheckState`: `BlockedAt` без `FailingSince` → `ArgumentException`.
  - `StateCodec`: туди-назад з `BlockedAt`; значення версії `1` → `null`; наявні фікстури з версією `1` перевести на `2`, а «невідому версію» — на `3`.
  - `HealthOptions`: `BlockedPause` від'ємне → помилка валідації; `0` проходить.
  - `CheckScheduleUseCase` (`FakeTimeProvider`):
    - `Blocked` → збережено `BlockedAt = зараз`;
    - наступний запуск у межах паузи → джерело не викликане, нічого не надіслано й не збережено;
    - запуск рівно на межі паузи (`зараз − BlockedAt = BlockedPause`) → джерело викликане;
    - після паузи `Ok` → `BlockedAt = null`, повідомлення про відновлення за `HealthPolicy`, як досі;
    - після паузи знову `Blocked` → `BlockedAt` оновлено, тривалість збою рахується від першого `FailingSince`, повідомлення про поломку за `AlertAfter`;
    - `BlockedPause = 0` → пауз немає;
    - результати, відмінні від `Blocked` (`ScheduleMissing`, `Unavailable`, `Failed`), не ставлять `BlockedAt`.
  - Workflow юніт-тестів не мають; їх перевіряють запуски (див. «Готово, коли»).

### Не входить

Heartbeat і захист від вимкнення розкладу через 60 днів неактивності (рішення власника); постійний хостинг; повідомлення про те, що запуск пропущено через паузу; повтори невдалого `docker pull`; підпис образу, SBOM, сканування вразливостей образу; очищення старих версій образу в GHCR; зміни `Dockerfile`, `compose.yaml`, `.env.example`; розділення на проєкти з «Майбутньої структури».

## Граничні випадки

- Запуск припав на паузу → код 0, у лозі «paused», стан не змінюється; пауза закінчується сама за часом, без запису.
- `Health:AlertAfter` менше за `BlockedPause` → повідомлення про поломку чекає кінця паузи, бо під час паузи джерело не опитується. Навмисно: без нового результату немає чого оцінювати.
- `BlockedAt` у майбутньому (годинник іншої машини) → `зараз − BlockedAt` від'ємне, менше паузи → пауза триває до `BlockedAt + BlockedPause`. Не обробляємо: запуски в одному хостингу.
- Збережений стан версії `1` → «не читається», перший запуск як без стану: повний графік.
- Два запуски накладаються → другий чекає першого (`concurrency`); стан читається після завершення попереднього.
- Образу ще немає в GHCR (перший запуск `check.yml` до `image.yml`) → `docker pull` падає, запуск червоний, лист від GitHub.
- Секрет не заданий → змінна порожня → валідація Options на старті → код 1, червоний запуск; у лозі назва ключа, без значення.

## Готово, коли

- Усі пункти «Входить» застосунку і граничні випадки, які він обробляє, покриті тестами; `dotnet build` без попереджень, `dotnet test` зелений — локально і в CI.
- `docker compose run --rm --build notifier` з `State__Enabled=false` → код 0, поведінка як до етапу.
- ADR 0009 і рядок в `index.md` є; файли контексту оновлено за «Входить».
- Стоп-точка: все вище виконано → «готово до перевірки», виконавець чекає власника й етап не закриває.
- Ручні кроки власника — одним заходом після стоп-точки:
  - у GitHub Secrets: `Dtek__AddressForm`, `Dtek__House`, `Telegram__BotToken`, `Telegram__ChatId`, `State__Key`, `State__GitHub__PAT`;
  - видалити секрети `STATE_PAT` і `DTEK_ADDRESS_FORM` (spike читає нові назви) і `TELEGRAM__ENABLED` (`check.yml` задає `Telegram__Enabled` сам);
  - якщо `docker pull` не має доступу до образу — у налаштуваннях пакета `outagewatch` дати репозиторію доступ (Manage Actions access).
- Після ручних кроків виконавець і власник:
  - `image.yml` зелений, образ з тегами `latest` і SHA є в GHCR;
  - `check.yml` зелений; у Telegram прийшов поточний графік; змінна `STATE` з'явилася; наступний запуск нічого не надсилає;
  - лог запусків прочитано: усі `***` у ньому лише в блоках `env:`;
  - `concurrency`: два пуші поспіль із тимчасовим тригером запустили два `check.yml`; job другого стартував після завершення першого (час у списку запусків). «Re-run all jobs» для цього не годиться: GitHub відмовляє, поки workflow ще виконується;
  - тимчасовий тригер прибрано, тож після злиття працюють лише `schedule` і `workflow_dispatch`.
- У `roadmap.md` записано, що видно з перших запусків щодо запізнення cron (інтервали між запусками); блокування WAF за ці запуски (ризик з `00-feasibility.md`) — лише у «Вже зроблено».

## Вже зроблено

- Код паузи: `CheckState.BlockedAt`, `Health:BlockedPause`, `StateDto` версії `2`, тести; збірка без попереджень, 415 тестів зелені (8 `Explicit` пропущено).
- `image.yml`, `check.yml` (без тимчасового тригера `push` у `check.yml`), ADR 0009, файли контексту.
- Smoke: `docker compose run --rm --build notifier` з `State__Enabled=false` → код 0, графік надіслано.
- Перевірено запусками з гілки: `image.yml` зелений, образ з тегами `latest` і SHA в GHCR; `check.yml` зелений, графік у Telegram, змінна `STATE` створена, наступний запуск нічого не надіслав.
- Тимчасові тригери `push` на гілку з обох workflow прибрано.
- Лог без адреси: `check` запускає образ командами `docker login`, `docker pull --quiet`, `docker run` без дій і `container:` (ADR 0009); у лозі `***` лише в блоках `env:`. Ручний запуск `check` з `main` після злиття (образ уже перезібрано, логів `HttpClient` у ньому нема): `***` лише в блоках `env:`, `State: loaded`, `Source result: Ok`, ~44 с (`docker pull` ~35 с), нічого не надіслано. Лог першого запуску за розкладом ще треба прочитати.
- `concurrency`: два пуші поспіль запустили два `check`; job другого створено за секунду після завершення першого; власник побачив у другого статус «Waiting».
- Не видно до злиття: запізнення cron і блокування WAF (`schedule` працює лише з `main`). Через 37 хв після злиття (17:46 → 18:23 за Києвом) запусків `event=schedule` було 0; блокування WAF ще не спостерігали.
- Запусків за розкладом 0 і через ~3 год (17:46 → 20:39 за Києвом). Перехід на cron в UTC без `timezone` (`78f1485`) відкочено: ключ `timezone` GitHub підтримує з березня 2026 ([changelog](https://github.blog/changelog/2026-03-26-github-actions-late-march-2026-updates)). Документовані причини не підходять: файл у гілці за замовчуванням, репо публічне й активне, workflow не вимкнено. Відомі скарги на години затримки чи відсутність `schedule` у нових репо без пояснень GitHub ([#185355](https://github.com/orgs/community/discussions/185355), [#201738](https://github.com/orgs/community/discussions/201738)).
- Пропозиція, вирішує архітектор: якщо `schedule` так і не запрацює — зовнішній безкоштовний cron (напр. cron-job.org) викликає `POST /repos/{owner}/{repo}/actions/workflows/check.yml/dispatches` з `{"ref":"main"}`; у #185355 після такого переходу запуски приходили вчасно. Ціна: PAT з правом запуску workflow зберігається у третьої сторони, нова зовнішня залежність, ADR.
- Рішення власника: етап закрито без запусків за розкладом; `check` лишається з `schedule` (`Europe/Kyiv`) і ручним `workflow_dispatch`, власник стежить за запусками, зовнішній тригер — після завершення проєкту. Лог першого запуску за розкладом, коли він з'явиться, читається окремо.
