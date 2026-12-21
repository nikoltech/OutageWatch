# Implementation Plan: Межі шарів перевіряє тест

**Branch**: `015-architecture-boundary-test` | **Date**: 2026-12-21 | **Spec**: [spec.md](./spec.md)

## Summary

Один новий тестовий клас у `Architecture/` перевіряє дві межі з `architecture.md`: `Domain` ↛ `Application` і взаємну незалежність адаптерів `Infrastructure/`. Залежності читає NetArchTest (єдиний новий пакет, лише в тестовому проєкті). Список адаптерів береться зі збірки, тож новий адаптер охоплюється без правки тесту. Допоміжний метод перевіряють фікстурні типи з навмисним порушенням — так доводиться, що тест справді падає. Деталі — `research.md`, `data-model.md`.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: + `NetArchTest.Rules` 1.3.2 (лише тестовий проєкт, фіксована версія)

**Storage**: N/A

**Testing**: xUnit v3 на Microsoft.Testing.Platform; офлайн, детермінований

**Target Platform**: локально й CI (`dotnet test`), окремого кроку немає

**Project Type**: консольний сервіс з шарами Domain / Application / Notifier

**Performance Goals**: N/A (аналіз двох збірок — частки секунди)

**Constraints**: без зміни продакшн-коду й поведінки (C1); наявні архітектурні тести не чіпати (C2)

**Scale/Scope**: 1 новий тестовий файл, 1 рядок пакета, 1 речення в `architecture.md`

Відкритих `NEEDS CLARIFICATION` немає: вибір інструмента — у `research.md`.

## Constitution Check

| Принцип | Оцінка |
|---------|--------|
| I. Working code | Поточний код порушень не має (перевірено пошуком посилань між просторами імен); справжню перевірку дає сам тест. Якщо він знайде порушення — зупинка й звіт власнику, а не виняток у правилі |
| II. Simplicity | Один клас, один пакет, без власних абстракцій над NetArchTest |
| III. Privacy | Не зачіпає дані |
| IV. Code and composition | Продакшн-код не змінюється; нова залежність лише в тестовому проєкті, версія фіксована (`build.md`) |
| V. Tests | Інваріант, який рефакторинг ламає мовчки → `Architecture/`; офлайн і детермінований; класи `<Type>Tests`, методи `Member_Condition_Expected` (`tests.md`) |

Порушень немає; після дизайну — те саме.

## Project Structure

### Documentation (this feature)

```text
specs/015-architecture-boundary-test/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── tasks.md             # /speckit-tasks
```

`contracts/` немає: зовнішніх інтерфейсів фіча не додає.

### Source Code

```text
tests/OutageWatch.Tests/
├── OutageWatch.Tests.csproj                  # + PackageReference NetArchTest.Rules 1.3.2
└── Architecture/
    └── LayerBoundaryTests.cs                 # новий: дві межі + перевірка самого механізму на фікстурах

context/architecture.md                       # «за бажання — тест архітектури» → тест є
```

**Structure Decision**: наявна структура; нових тек у `src/` немає. Фікстурні типи — вкладені в `LayerBoundaryTests.cs` (окремі простори імен у тестовій збірці), щоб не множити файли.

## Дизайн тесту

- `Domain_DoesNotDependOnApplication` — типи `OutageWatch.Core.Domain` у збірці `Core`; заборона на `OutageWatch.Core.Application`.
- `Adapters_DoNotDependOnEachOther` — адаптери = перші сегменти простору імен під `OutageWatch.Notifier.Infrastructure.`, окрім `Resilience`, зчитані зі збірки `Notifier`; для кожного адаптера заборона на решту. Типи прямо в `Infrastructure` (`DependencyInjection`) — корінь, не адаптер, їх не перевіряють.
- Спільний метод `FindViolations(assembly, namespace, forbiddenNamespaces)` повертає рядки «тип → заборонений простір імен»; тест робить `Assert.Empty`. Якщо в просторі імен немає жодного типу — метод кидає виняток (FR-008), щоб правило не проходило вхолосту.
- Два тести механізму на фікстурах (порушення виявляється; чиста залежність не дає хибного падіння) — за зразком `CaptiveDependencyTests`, що перевіряє й сам пошук, і композицію.
- Docstring класу каже, що ламається без нього (`tests.md`).

## Порядок і паралельність

Усе в одному файлі й одному csproj — розбиття на паралельні кроки немає. Послідовно: пакет → тест → правка `architecture.md` → build і тести → тимчасове порушення для ручної перевірки (`quickstart.md`), яке потім прибирається й не комітиться.

## Complexity Tracking

Порушень немає.
