# Tasks: Позапланові відключення окремим повідомленням

**Input**: `specs/013-unscheduled-outages/` — `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/messages.md`, `quickstart.md`

**Prerequisites**: .NET 10 SDK; без мережі й секретів. Перед кодом — `.claude/rules/dotnet/code.md`, `.claude/rules/dotnet/tests.md`, `.claude/rules/comments.md`; перед текстом повідомлень — `context/message-format.md`.

**Tests**: потрібні (принцип V конституції, сценарії `quickstart.md`): детерміновані, офлайн, час явно.

**Format**: `- [ ] T### [P?] [US?] опис з файлом`. `[P]` — інший файл і немає залежності від незавершеного завдання.

Шляхи: `Core` = `src/OutageWatch.Core`, `Text` = `src/OutageWatch.Notifier/Infrastructure/Messengers/MessageText`, `Tests` = `tests/OutageWatch.Tests`.

## Phase 1: Foundational (блокує всі історії)

Три незалежні файли: можна паралельно.

- [ ] T001 [P] У `Core/Domain/SnapshotDiff.cs` давати `AddressOutageChanged` лише коли змінилися `Reason`, `Start` або `End` (`data-model.md`, `AddressOutage`); зміна самого `Type` — не зміна. Тести — у `Tests/Domain/SnapshotDiffAddressTests.cs` (поява, зникнення, зміна `Reason`/`End`/`Start`, зміна лише `Type` → без змін)
- [ ] T002 [P] У `Core/Application/Notification.cs` додати `UnscheduledOutage(AddressOutage Outage, DateTimeOffset CheckedAt)` і `UnscheduledOutageEnded(DateTimeOffset CheckedAt)` за `data-model.md` («Нове в Application»). Тест — у `Tests/Application/NotificationTests.cs` за наявним шаблоном
- [ ] T003 [P] У `Text/Moment.cs` додати перевірку «відключення діє»: `Start` ≤ «зараз» у поясі розкладу (`data-model.md`, «Правила»; `End` не враховується, Q3). Тест — у новому `Tests/Infrastructure/Messengers/MessageText/MomentTests.cs` (початок у минулому, зараз, у майбутньому, межа дня)

**Checkpoint**: Domain, записи й перевірка «діє» готові.

## Phase 2: User Story 1 — окреме повідомлення про відключення (P1) 🎯 MVP

**Goal**: нове чи змінене відключення дає одне окреме повідомлення; незмінене — нічого.

**Independent Test**: сценарії 1–4, 6, 9 з `quickstart.md`.

- [ ] T004 [P] [US1] Створити `Text/OutageText.cs`: два рядки відключення за таблицею й правилами `contracts/messages.md` (діє / ще не почалося; кінець сьогодні, іншого дня, відсутній; крапка після причини лише якщо її немає; порожня причина → без другого рядка). Використовується в T005 і T013. Тести — `Tests/Infrastructure/Messengers/MessageText/OutageTextTests.cs` (усі п'ять рядків таблиці, причина з крапкою й без, порожня, без адреси — C3)
- [ ] T005 [US1] У `Text/MessageTextBuilder.cs` обробити `Notification.UnscheduledOutage` через `OutageText` (без кнопки, один блок). Тест — у наявному тестовому файлі `MessageTextBuilder` у `Tests/Infrastructure/Messengers/MessageText/`
- [ ] T006 [US1] У `Core/Application/CheckScheduleUseCase.cs` (`ScheduleNotifications`): відділити `AddressOutageChanged` від змін графіка; решта змін → `ScheduleChanged` (без цього запису; лише з нього зміна не дає `ScheduleChanged`); `Current` не `null` → `UnscheduledOutage`; порядок `QueuesChanged`, відключення, `ScheduleChanged` (`data-model.md`, «Правила»); перший запуск — `CurrentSchedule`, далі `UnscheduledOutage`, якщо відключення є. Залежить від T001, T002
- [ ] T007 [US1] Тести `CheckScheduleUseCase` у `Tests/Application/CheckScheduleUseCaseTests.cs`: сценарії 1, 2, 3, 4, 6, 8, 9 з `quickstart.md` (зміна графіка за діючого відключення дає `ScheduleChanged` як зазвичай; збій надсилання → стан не збережено, наступний запуск повторює). Після T006
- [ ] T008 [P] [US1] Тест у `Tests/Infrastructure/Messengers/Telegram/`: `UnscheduledOutage` (і пізніше `UnscheduledOutageEnded`) надсилається без кнопки «В WhatsApp» (FR-011, Q2). Після T005; зміна коду `TelegramNotifier` не очікується — якщо тест падає, зупинитися й повідомити

**Checkpoint**: MVP — відключення приходить окремо, без дублів.

## Phase 3: User Story 2 — повідомлення про завершення (P2)

**Goal**: зникнення відключення зі знімка дає одне повідомлення «більше не діє».

**Independent Test**: сценарій 5 з `quickstart.md`; повторні перевірки — тиша.

- [ ] T009 [US2] У `Core/Application/CheckScheduleUseCase.cs`: `Current` = `null` при `Previous` не `null` → `UnscheduledOutageEnded` (там само порядок, що в T006). Після T006
- [ ] T010 [P] [US2] У `Text/MessageTextBuilder.cs` обробити `Notification.UnscheduledOutageEnded`: `✅ Відключення поза графіком більше не діє. Графік у силі.` (`contracts/messages.md`). Те саме для скасованого до початку (рішення 6 `research.md`). Після T005 (той самий файл)
- [ ] T011 [US2] Тести: у `Tests/Application/CheckScheduleUseCaseTests.cs` — відключення зникло → одне `UnscheduledOutageEnded`, наступна перевірка → нічого, збій джерела не вважається завершенням (edge case spec); у тестах `MessageTextBuilder` — текст завершення. Після T009, T010

**Checkpoint**: US1 і US2 працюють незалежно від повідомлень з графіком.

## Phase 4: User Story 3 — графік не вводить в оману (P3)

**Goal**: у діючому відключенні повідомлення з графіком починаються з ремарки й не називають стан за графіком; рядок про відключення з графіка зникає.

**Independent Test**: сценарій 7 з `quickstart.md`; повідомлення з графіком за активного відключення й без нього.

Усі три завдання правлять різні файли тексту, але T012 і T013 — один `ScheduleText.cs`, тож послідовно.

- [ ] T012 [US3] У `Text/ScheduleText.cs` прибрати `AddressLines` (рядок про відключення внизу) і його виклики (FR-008). Тести — оновити наявні `ScheduleText`-тести, що очікували рядок
- [ ] T013 [US3] У `Text/ScheduleText.cs` (`Current`, `Changed`): якщо відключення діє (T003) — ремарка з `OutageText` (T004) першим блоком, порожній рядок, заголовок підчерги без `· 🔴/🟢 …` (`contracts/messages.md`, «Ремарка»); якщо не діє чи його немає — як зараз (FR-015). Після T012
- [ ] T014 [P] [US3] У `Text/ChangeSummary.cs` прибрати запис «Відключення за адресою» (`AddressOutageChanged` і `AddressChange`) з переліку «Що змінилося» (FR-008). Тест — оновити наявний
- [ ] T015 [US3] Тести ремарки в `Tests/Infrastructure/Messengers/MessageText/`: відключення діє → ремарка й заголовок без стану (`CurrentSchedule` і `ScheduleChanged`); початок у майбутньому → ремарки немає, стан є; відключення немає → як раніше (SC-005). Після T013

**Checkpoint**: усі три історії працюють.

## Phase 5: Polish

- [ ] T016 Перенести остаточний текст `contracts/messages.md` у `context/message-format.md`; оновити `src/OutageWatch.Core/Application/AGENTS.md` (два нові види, порядок у запуску) за `.claude/rules/context-files.md`
- [ ] T017 Пройти сценарій 10 з `quickstart.md`: у жодному тексті немає адреси, номера будинку й токенів (C3, SC-003) — тест у `Tests/Infrastructure/Messengers/MessageText/` з фікстурою, де `AddressOutage` має «адресоподібну» причину
- [ ] T018 `dotnet build OutageWatch.slnx` без попереджень і `dotnet test --solution OutageWatch.slnx`; перевірити кількість виконаних тестів (код виходу 8 — тести не запустилися)

## Dependencies & Execution Order

- Phase 1 (T001–T003) → усі історії. Усередині фази — паралельно.
- US1 (T004–T008) — MVP. T004 ‖ T006 (після T001, T002); T005 після T004; T007 після T006; T008 після T005.
- US2 (T009–T011) після T006 і T005 (ті самі файли).
- US3 (T012–T015) залежить лише від T003, T004; з US1/US2 не пов'язана, але T010 і T005 правлять `MessageTextBuilder.cs`, тож відключення в тексті — послідовно.
- Polish — після всіх історій.

## Parallel Example

```text
Phase 1:   T001 ‖ T002 ‖ T003
US1:       T004 ‖ T006 (після Phase 1)  →  T005, T007  →  T008
US3 (T014) ‖ US2 (T009) — різні файли
```

## Implementation Strategy

1. Phase 1 → US1 → зупинитися, перевірити (MVP: окреме повідомлення без дублів).
2. US2 → US3 → Polish.
3. Один змістовний коміт на когерентну зміну (правило `commit-messages.md`); кожен коміт збирається й проходить тести.

## Свідомо поза межами

Нагадування в момент початку, кнопки інших месенджерів, нове сховище — `plan.md`, «Свідомі спрощення».
