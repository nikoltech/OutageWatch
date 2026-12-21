# Quickstart: Межі шарів перевіряє тест

## Запуск

```powershell
dotnet test --solution OutageWatch.slnx --filter-method "*LayerBoundaryTests*"
```

Очікувано: усі тести класу проходять; у виводі кількість тестів більша за 0 (код виходу 8 — не запустився жоден).

## Перевірка, що тест справді ловить порушення

1. У будь-якому типі `src/OutageWatch.Core/Domain/` тимчасово згадати тип з `OutageWatch.Core.Application` (поле чи виклик).
2. Запустити команду вище: `Domain_DoesNotDependOnApplication` падає й називає цей тип та `OutageWatch.Core.Application`.
3. Те саме для адаптерів: тип у `Infrastructure/State` тимчасово використовує тип з `Infrastructure/Dtek` — падає `Adapters_DoNotDependOnEachOther`.
4. Скасувати тимчасові правки (`git restore src`), повторити запуск — усе проходить. Тимчасові правки не комітяться.

## Повний прогін

```powershell
dotnet build OutageWatch.slnx
dotnet test --solution OutageWatch.slnx
```

Очікувано: збірка без попереджень, усі тести проходять, кількість тестів зросла на нові.
