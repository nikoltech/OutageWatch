# Tasks: Зміна графіка не зникає з повідомлення мовчки

**Input**: `specs/014-change-wording-guard/` — `plan.md`, `spec.md`, `research.md`, `data-model.md`, `quickstart.md`

**Prerequisites**: .NET 10 SDK; без мережі й секретів. Перед кодом — `.claude/rules/dotnet/code.md`, `.claude/rules/dotnet/tests.md`, `.claude/rules/comments.md`.

**Tests**: лише тест повноти (FR-002); решта — наявні тести як сітка безпеки (C1, SC-002). Очікувані тексти в наявних тестах не змінювати: якщо тест падає, зупинитися й повідомити.

**Format**: `- [ ] T### [P?] [US?] опис з файлом`. `[P]` — інший файл і немає залежності від незавершеного завдання.

Шляхи: `Core` = `src/OutageWatch.Core`, `Text` = `src/OutageWatch.Notifier/Infrastructure/Messengers/MessageText`, `Tests` = `tests/OutageWatch.Tests`.

## Phase 1: Foundational (блокує все)

- [X] T001 У `Core/Domain/ScheduleChange.cs` додати `public abstract record QueueScheduleChange(QueueId Queue) : ScheduleChange;` і перевести на неї `DayPublished`, `DayWithdrawn`, `OutageAdded`, `OutageRemoved`, `OutageChanged`, передаючи `Queue` у базу (`data-model.md`, `QueueScheduleChange.Queue`; `research.md`, рішення 1). `QueueAdded`, `QueueRemoved`, `AddressOutageChanged` не чіпати. Docstring бази — одне речення: зміна всередині графіка однієї підчерги; додана чи прибрана підчерга такою не є. Решта коду не змінюється; build і всі тести проходять

**Checkpoint**: домен готовий; далі T002 і T003 — паралельно.

## Phase 2: User Story 1 — несформульований вид не проходить непомітно (P1) 🎯 MVP

**Goal**: підчерга береться з бази; невідомий вид кидає; тест перебирає всі види.

**Independent Test**: ручна перевірка з `quickstart.md` (кроки 1–4).

- [X] T002 [US1] Після T001, файли `Text/ChangeSummary.cs` і `Text/ScheduleText.cs` (разом: без `QueueOf` `ScheduleText` не збирається). У `ChangeSummary`: прибрати `QueueOf`; у `Lines` підчергу брати через `change is QueueScheduleChange`; у `Describe` замінити `_ => null` на явну гілку `QueueAdded or QueueRemoved or AddressOutageChanged => null` і `_ => throw new ArgumentOutOfRangeException(nameof(change), change, "...")` у стилі `MessageTextBuilder.Build` (`research.md`, рішення 2). У `ScheduleText.QueueLines` — фільтр змін підчерги через `QueueScheduleChange`. Порядок рядків і текст — без змін (C1, C3)
- [X] T003 [P] [US1] Після T001, новий `Tests/Architecture/ChangeWordingTests.cs`: тест `Lines_EveryChangeKind_IsWordedOrSkipped` знаходить усі неабстрактні публічні нащадки `ScheduleChange` у збірці Core, для кожного бере зразок із приватної фабрики (switch по типу; невідомий тип — провал з назвою типу й підказкою додати зразок і формулювання) і подає його в `ChangeSummary.Lines` зі знімком, де підчерга зразка показана; тест падає, якщо `Lines` кидає, і повідомлення провалу містить назву типу (SC-003; `research.md`, рішення 3). Дані — з `Tests/TestSupport/` (`Schedules` тощо). Docstring тесту: що зламається без нього (новий вид тихо зникне зі списку «Що змінилося»). Проходить і до, і після T002

**Checkpoint**: захист працює (FR-001, FR-002).

## Phase 3: User Story 3 — формат проміжку в одному місці (P2)

**Goal**: `ScheduleText` бере з `ChangeSummary` лише рядки списку (`Lines`), а формат проміжку — з `TextFormat`.

**Independent Test**: у `ScheduleText.cs` єдине звернення до `ChangeSummary` — виклик `Lines`; `ChangeSummary.Span` більше не існує; тексти незмінні.

- [X] T004 [US3] Після T002 (ті самі файли): перенести `Span(Interval)` з `Text/ChangeSummary.cs` у `Text/TextFormat.cs` як `TextFormat.Span`; оновити виклики в `ChangeSummary.cs` і `ScheduleText.cs` (`research.md`, рішення 4; FR-003)

**Checkpoint**: усі продакшн-зміни зроблено.

## Phase 4: Перевірка (User Story 2 — повідомлення не змінюються, P1)

- [X] T005 `dotnet build OutageWatch.slnx` без попереджень; `dotnet test --solution OutageWatch.slnx` — усі тести проходять, кількість у виводі не нуль; `git diff main -- tests` не змінює жодного очікуваного тексту в тестах повідомлень (C1, SC-002, FR-004)
- [X] T006 Ручна перевірка захисту за `quickstart.md` (кроки 1–4: тест падає без зразка, потім без формулювання); зміни відкотити, не комітити (SC-001, SC-003)

## Dependencies

```text
T001 ──┬── T002 ── T004 ──┐
       └── T003 ──────────┴── T005 ── T006
```

- US1 (T002, T003) залежить лише від T001.
- US3 (T004) — після T002: ті самі файли.
- US2 не має власних завдань: це інваріант, який перевіряє T005.

## Parallel Execution

Після T001 — два виконавці:

- **Виконавець A**: T002, потім T004 (`ChangeSummary.cs`, `ScheduleText.cs`, `TextFormat.cs`).
- **Виконавець B**: T003 (лише `Tests/Architecture/ChangeWordingTests.cs`). Бажано не бачити реалізації T002: тест пишеться за spec і `research.md`.

Файли A і B не перетинаються. T005–T006 — після обох.

## Implementation Strategy

- MVP — T001–T003: захист від тихого зникнення (суть фічі).
- T004 — окрема дрібна зміна; без неї фіча вже корисна.
- Коміти: один коміт на фічу після T005 (кожне завдання окремо збирається й проходить тести, тож можна й розбити, якщо власник захоче).
