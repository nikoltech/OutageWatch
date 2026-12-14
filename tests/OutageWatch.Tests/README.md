# Тести

Звичайні тести не ходять у мережу й нічого не шлють:

```powershell
dotnet test --solution OutageWatch.slnx
```

## Живі тести

`Explicit`: запускаються лише вручну. Вони можуть слати справжні повідомлення й змінювати справжні сервіси; звичайні тести — ніколи. Ключі беруться зі змінних оточення або з `.env` у корені репозиторію.

| Тест | Що робить | Ключі | Команда |
|---|---|---|---|
| Telegram | шле одне справжнє повідомлення в чат | `Telegram__BotToken`, `Telegram__ChatId` | `dotnet test --solution OutageWatch.slnx --explicit on --filter-trait "Telegram=live"` |
| GitHub (стан) | створює, читає, оновлює й видаляє змінну `STATE_LIVE_TEST`; `STATE` не чіпає | `State__GitHub__PAT`, `State__GitHub__Repository` | `dotnet test --solution OutageWatch.slnx --explicit on --filter-trait "GitHub=live"` |
| ДТЕК (браузер) | відкриває справжній сайт у Chromium | `Dtek__City`, `Dtek__Street`, `Dtek__House` (`house:<ключ будинку>`) | `docker compose -f compose.test.yaml run --rm --build live-test` |

Браузерні тести на записаній сторінці, без мережі: `docker compose -f compose.test.yaml run --rm --build offline-test`.
