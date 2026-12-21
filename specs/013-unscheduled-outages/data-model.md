# Data model

Нових сутностей у сховищі немає; `StateDto` і його версія `2` не змінюються (FR-017).

## Наявне, без змін

- `AddressOutage(Type, Reason, Start, End?)` — поточне відключення за адресою; `End = null` означає «час не уточнено». `Start`/`End` у часі ДТЕК (`ScheduleTime.ZoneId`).
- `Snapshot.AddressOutage` — відключення на момент перевірки або `null`; уже зберігається в стані.
- `AddressOutageChanged(Previous?, Current?)` — зміна відключення між знімками.

## Зміни в Domain

- `SnapshotDiff.Compare` дає `AddressOutageChanged`, лише коли змінилися `Reason`, `Start` або `End`; зміна самого `Type` — не зміна.

## Нове в Application

`Notification` отримує два записи (дані без розмітки, як решта):

| Запис | Поля | Коли |
|-------|------|------|
| `UnscheduledOutage` | `AddressOutage Outage`, `CheckedAt` | відключення з'явилося або змінилося (`Current` не `null`) |
| `UnscheduledOutageEnded` | `CheckedAt` | відключення зникло зі знімка (`Current` = `null`) |

## Правила

- «Діє» = `Start` ≤ «зараз» у поясі розкладу; обчислює `MessageText` через `Moment`. «Зараз» — `CheckedAt`.
- Ремарка в повідомленні з графіком і прибраний стан у заголовку підчерги — лише коли відключення діє.
- Перший запуск (стану немає): `CurrentSchedule`, далі, якщо відключення є, `UnscheduledOutage`.
- Порядок у запуску: `QueuesChanged`, відключення (нове чи зміна, або завершення), `ScheduleChanged`; стан зберігається після успішного надсилання всіх (C2).

## Переходи

```
немає → є            UnscheduledOutage
є → є (інші Reason/Start/End)  UnscheduledOutage
є → є (лише Type)              нічого
є → немає            UnscheduledOutageEnded
немає → немає        нічого
```
