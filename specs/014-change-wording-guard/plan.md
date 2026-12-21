# Implementation Plan: Зміна графіка не зникає з повідомлення мовчки

**Branch**: `014-change-wording-guard` | **Date**: 2026-12-21 | **Spec**: [spec.md](./spec.md)

## Summary

Зміни всередині підчерги отримують у домені спільну базу `QueueScheduleChange` з `Queue`; `ChangeSummary.QueueOf` зникає, код повідомлень читає підчергу з бази. `ChangeSummary.Describe` явно перелічує види, яких немає в списку змін, і кидає на невідомому виді; новий тест в `Architecture/` перебирає всі види змін і подає зразок кожного в `ChangeSummary`. `Span` переїжджає в `TextFormat`. Тексти повідомлень побайтно ті самі. Деталі — `research.md`, `data-model.md`.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: без нових

**Storage**: без змін (стан зберігає знімки, не зміни)

**Testing**: xUnit на Microsoft.Testing.Platform; наявні тести текстів — сітка безпеки для C1

**Target Platform**: GitHub Actions, запуск-і-вихід

**Project Type**: консольний сервіс з шарами Domain / Application / Notifier

**Performance Goals**: N/A

**Constraints**: без зміни поведінки (C1–C3); домен не знає про повідомлення

**Scale/Scope**: 4 продакшн-файли, 1 новий тестовий

Відкритих `NEEDS CLARIFICATION` немає.

## Constitution Check

| Принцип | Оцінка |
|---------|--------|
| I. Working code | Кожен крок збирається й проходить тести окремо (порядок у «Порядок і паралельність») |
| II. Simplicity | Одна нова абстрактна база, один тест; без нових механізмів |
| III. Privacy | Не зачіпає дані; тексти не змінюються |
| IV. Code and composition | Домен лишається чистим (`Domain/AGENTS.md`); рефлексія лише по публічних типах (`code.md`); `_ => throw` як у `MessageTextBuilder` |
| V. Tests | Тест повноти — інваріант, який рефакторинг ламає мовчки → `Architecture/` (`tests.md`); офлайн, детермінований |

Порушень немає; після дизайну — те саме.

## Project Structure

### Documentation (this feature)

```text
specs/014-change-wording-guard/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── tasks.md             # /speckit-tasks
```

`contracts/` немає: зовнішніх інтерфейсів фіча не змінює.

### Source Code

```text
src/OutageWatch.Core/Domain/
└── ScheduleChange.cs                         # + QueueScheduleChange; 5 видів наслідують її

src/OutageWatch.Notifier/Infrastructure/Messengers/MessageText/
├── TextFormat.cs                             # + Span(Interval)
├── ChangeSummary.cs                          # − QueueOf, − Span; Describe: явний пропуск + throw
└── ScheduleText.cs                           # QueueScheduleChange замість QueueOf; TextFormat.Span

tests/OutageWatch.Tests/Architecture/
└── ChangeWordingTests.cs                     # новий: кожен вид зміни сформульований або пропущений
```

**Structure Decision**: наявна структура; нових тек немає.

## Порядок і паралельність

Розбиття за файлами, щоб паралельні кроки не торкалися одних і тих самих файлів:

1. **Домен** (`ScheduleChange.cs`) — спершу, сам. Збирається без змін в інших місцях: властивість `Queue` лишається на тих самих видах.
2. Після кроку 1, **паралельно**:
   - **2a. MessageText** (`TextFormat.cs`, `ChangeSummary.cs`, `ScheduleText.cs`) — один виконавець, послідовно: спершу підчерга й виняток (`ChangeSummary.cs`, `ScheduleText.cs` разом — без `QueueOf` `ScheduleText` не збирається), потім перенесення `Span`; паралелити їх не можна, бо файли ті самі.
   - **2b. Тест повноти** (`Architecture/ChangeWordingTests.cs`) — новий файл, звертається лише до `ChangeSummary.Lines` і доменних типів; проходить і до, і після 2a (до 2a невідомі види не кидають, але й невідомих немає).
3. **Перевірка**: build, усі тести, ручна перевірка з `quickstart.md`.

Чесно: виграш від паралелі тут малий — 2b невеликий тест. Окремий агент виправданий хіба що як незалежний автор тесту, який не бачив реалізації 2a.

## Complexity Tracking

Порушень немає.
