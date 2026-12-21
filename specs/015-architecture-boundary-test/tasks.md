# Tasks: Межі шарів перевіряє тест

**Input**: `specs/015-architecture-boundary-test/` (spec.md, plan.md, research.md, data-model.md, quickstart.md)

**Tests**: сама фіча — тест; окремих тестів на тест немає, окрім перевірки механізму на фікстурах (US1).

Усе в одному тестовому проєкті й одному файлі, тож паралельних завдань немає. Продакшн-код не змінюється (C1); наявні `CaptiveDependencyTests` і `ChangeWordingTests` не чіпати (C2).

## Phase 1: Setup

- [X] T001 Додати `PackageReference` `NetArchTest.Rules` версії `1.3.2` (фіксована) у `tests/OutageWatch.Tests/OutageWatch.Tests.csproj`; `dotnet build OutageWatch.slnx` без попереджень.

## Phase 2: User Story 1 — порушення межі падає в тестах (P1) 🎯 MVP

**Goal**: заборонена залежність між шарами валить тести з назвою типу й забороненого простору імен (FR-001–FR-003, FR-007, FR-008).

**Independent Test**: `quickstart.md` — тимчасове порушення в `Domain` і між адаптерами валить відповідні тести.

- [X] T002 [US1] Створити `tests/OutageWatch.Tests/Architecture/LayerBoundaryTests.cs` (простір імен `OutageWatch.Tests.Architecture`, docstring класу: що ламається без тесту, за `tests.md`): допоміжний `FindViolations(assembly, namespace, forbiddenNamespaces)` повертає рядки «повна назва типу → заборонений простір імен» і кидає виняток, якщо в `namespace` немає жодного типу (FR-008); правила задавати повними іменами просторів (`research.md`, «Ризики»).
- [X] T003 [US1] У тому ж файлі додати `Domain_DoesNotDependOnApplication` (`OutageWatch.Core.Domain` ↛ `OutageWatch.Core.Application`, збірка `Core`) і `Adapters_DoNotDependOnEachOther`: адаптери — перші сегменти просторів імен під `OutageWatch.Notifier.Infrastructure.` у збірці `Notifier`, крім `Resilience`; тест стверджує, що серед знайдених є `Dtek`, `Messengers` і `State` (інакше правило пройшло б вхолосту); кожен адаптер перевіряється проти решти (FR-001, FR-002, FR-007, FR-008).
- [X] T004 [US1] У тому ж файлі додати фікстурні типи у вкладених просторах імен тестової збірки й тести механізму: `FindViolations_ForbiddenDependency_ReportsTypeAndNamespace` (порушення знайдено, рядок містить і тип, і заборонений простір), `FindViolations_EmptyNamespace_Throws` (FR-003, FR-008).

**Checkpoint**: `dotnet test --solution OutageWatch.slnx --filter-method "*LayerBoundaryTests*"` — запущено >0 тестів, усі проходять.

## Phase 3: User Story 2 — дозволені залежності не блокуються (P1)

**Goal**: перевірка не дає хибних падінь (FR-004).

**Independent Test**: на поточному коді обидва правила проходять, хоча адаптери користуються `Core` і `Resilience`.

- [X] T005 [US2] У `LayerBoundaryTests.cs` додати `FindViolations_AllowedDependency_ReportsNothing` (фікстура з дозволеною залежністю); переконатися, що `Domain_DoesNotDependOnApplication` і `Adapters_DoNotDependOnEachOther` проходять на поточному коді. Якщо ні — зупинитися й повідомити власника про знайдене порушення, правило не послаблювати.

## Phase 4: Polish

- [X] T006 Оновити `context/architecture.md`, розділ «Залежності»: замість «за бажання — тест архітектури: NetArchTest / ArchUnitNET» записати, що межі `Domain` ↛ `Application` і адаптерів між собою перевіряє `LayerBoundaryTests` (FR-006); звірити решту розділу зі спеком.
- [X] T007 Виконати перевірку з `quickstart.md`: тимчасове порушення в `Domain` і між адаптерами валить відповідні тести; повернути `git restore src`, тимчасові правки не комітити (SC-001).
- [X] T008 `dotnet build OutageWatch.slnx` без попереджень і `dotnet test --solution OutageWatch.slnx`: усі тести проходять, кількість тестів зросла на нові, код виходу не 8.

## Dependencies

T001 → T002 → T003 → T004 → T005 → T006 → T007 → T008 (один файл, послідовно). MVP — T001–T004.
