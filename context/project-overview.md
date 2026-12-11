# OutageWatch

## Призначення

Перевіряє графік ДТЕК Одеса для однієї підчерги й відключення за однією адресою; про будь-яку зміну пише в Telegram (текст + кнопки «В WhatsApp», «У Viber»), про поломку теж. Короткі запуски в GitHub Actions раз на 5 хв, 06:00–23:00 (Europe/Kyiv); ПК власника і Claude під час роботи не потрібні. Для щоденного користування вже є готовий бот «Мій інвертор» (miyinvertor.com.ua/map); OutageWatch — власна резервна реалізація і проєкт для портфоліо.

## Стек

C# / .NET 10, Playwright for .NET, xUnit, Telegram Bot API.

## Обмеження

- Без платного хостингу, без власного сервера, мінімум токенів.
- Невеликий сервіс з однією метою: рішення якомога простіші.

## Приватність

Підчерга, адреса й токени лише в GitHub Secrets / локально `.env`. Ніколи не потрапляють у репозиторій, логи, тексти помилок, артефакти, фікстури, назви тестів чи картинки; без автокомітів. Підчерга допустима в повідомленнях Telegram і в зашифрованому стані; адреса й токени — ніде.

## Мови

`context/` — українською; `AGENTS.md`, код і коміти — англійською.

## Команди

```powershell
dotnet build OutageWatch.slnx
dotnet run --project src/OutageWatch.Notifier
dotnet test --solution OutageWatch.slnx
dotnet test --solution OutageWatch.slnx --filter-method "*<MethodName>"
```

Тести на Microsoft.Testing.Platform: фільтри xUnit (`--filter-method`), не VSTest `FullyQualifiedName~`. Код виходу 8 — не запустився жоден тест.

## Читати перед дією

- `context/configuration.md` — перед зміною Options, повторів чи exit codes; після зміни файлу привести код у відповідність.
- `context/message-format.md` — перед зміною тексту чи розмітки повідомлень.
