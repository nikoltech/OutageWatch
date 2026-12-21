# Implementation Plan: Позапланові відключення окремим повідомленням

**Branch**: `013-unscheduled-outages` | **Date**: 2026-12-21 | **Spec**: [spec.md](./spec.md)

## Summary

Відключення за адресою (`AddressOutage`) уже читається, зберігається в знімку й порівнюється. Фіча змінює лише його подачу: виносить у власні повідомлення (нове чи змінене; завершення), прибирає з повідомлень про графік рядок внизу й запис у «Що змінилося», а коли відключення діє, додає до повідомлень з графіком ремарку й прибирає стан підчерги. Джерело ДТЕК, стан і ключові контракти не змінюються. Деталі — `research.md`, `data-model.md`, `contracts/messages.md`.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**: без нових (Playwright, xUnit v3 на Microsoft.Testing.Platform, Telegram Bot API — наявні)

**Storage**: наявний зашифрований стан (`CheckState` → `StateDto`, версія `2`); без змін

**Testing**: xUnit; Domain і Application — без I/O, час явно; тексти — `MessageTextBuilder`-тести

**Target Platform**: GitHub Actions, запуск-і-вихід

**Project Type**: консольний сервіс з шарами Domain / Application / Notifier

**Performance Goals**: N/A

**Constraints**: приватність (`context/privacy.md`), простота, без нового сховища

**Scale/Scope**: одна адреса

Відкритих `NEEDS CLARIFICATION` немає. Spike підтвердив, що відключення є у відповіді, а аварійні мають `type` `2`. Порожній кінець і майбутній початок у живих даних не знайдено; дизайн не залежить від цього (`research.md`, рішення 1).

## Constitution Check

| Принцип | Оцінка |
|---------|--------|
| I. Працюючий код, без терпимих порушень | так; свідомо змінюється поведінка старих повідомлень (FR-008) — тести оновлюються, не обходяться |
| II. Простота | так; один новий запис на подію, без нових сховищ і абстракцій |
| III. Приватність | так; адреси в тексті немає (C3) |
| IV. Код і композиція | так; нових сервісів і Options немає |
| V. Тести | так; детерміновані, офлайн |

Після дизайну: порушень немає.

## Project Structure

### Documentation (this feature)

```text
specs/013-unscheduled-outages/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/messages.md
└── tasks.md             # створює /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── OutageWatch.Core/
│   ├── Domain/SnapshotDiff.cs                  відключення = зміна лише Reason/Start/End
│   └── Application/
│       ├── Notification.cs                     + UnscheduledOutage, UnscheduledOutageEnded
│       └── CheckScheduleUseCase.cs             відділити AddressOutageChanged від змін графіка
└── OutageWatch.Notifier/Infrastructure/Messengers/MessageText/
    ├── MessageTextBuilder.cs                   + два види
    ├── ScheduleText.cs                         ремарка замість рядка внизу; заголовок без стану
    ├── ChangeSummary.cs                        прибрати запис про відключення
    ├── Moment.cs                               + «настав час»
    └── (новий файл тексту відключення)         спільний для ремарки й окремого повідомлення

tests/OutageWatch.Tests/                        Domain, Application, MessageText, Telegram (без кнопки)

context/message-format.md, src/…/Application/AGENTS.md   при закритті фічі
```

**Structure Decision**: змін у `Dtek/` і `State/` немає; `TelegramNotifier` не міняється (кнопка вже лише для двох видів графіка).

## Свідомі спрощення

- Нагадування в момент початку оголошеного відключення не робимо (`context/roadmap.md`).
- Для скасованого до початку й для завершеного відключення один текст.
- Порожній кінець і майбутній початок не підтверджені живими даними; покриті тестами на фікстурах (`research.md`, рішення 1).

## Порядок завдань

Для `tasks.md`: завдання з різних файлів і без спільних залежностей позначати `[P]`.

1. **Паралельно** (різні файли, кожне з тестами в тому ж завданні):
   - `SnapshotDiff`: зміна лише `Reason`/`Start`/`End`.
   - `Notification`: `UnscheduledOutage`, `UnscheduledOutageEnded`.
   - `Moment`: перевірка «відключення діє».
   - Текст відключення (`OutageText`, спільний для ремарки й окремого повідомлення) — після `Moment`, у US1.
2. **Після групи 1**: `CheckScheduleUseCase` (відділити `AddressOutageChanged`, порядок у запуску, перший запуск) — залежить від `SnapshotDiff` і `Notification`.
3. **Після груп 1–2** (послідовно, спільні файли тексту): `MessageTextBuilder` (два види), `ScheduleText` (ремарка, заголовок без стану), `ChangeSummary` (прибрати запис).
4. **Тест Telegram без кнопки** — після п. 3.
5. **Наприкінці**: `context/message-format.md`, `src/…/Application/AGENTS.md`.

## Complexity Tracking

Порушень немає.
