# 0007. `Telegram.Bot` замість `HttpClient`

## Статус

Ухвалено

## Контекст

Надсилання в Telegram (ADR 0005) потребує клієнта Bot API: запит `sendMessage` з inline-кнопкою і розбір помилок (429 з `retry_after`, 401, 400).

## Рішення

Пакет `Telegram.Bot` 22.x. `TelegramBotClient` отримує `HttpClient` з `IHttpClientFactory` (іменований клієнт модуля), помилки класифікуються за `ApiRequestException.ErrorCode`.

## Наслідки

- Одна залежність, але типи запитів, відповідей і помилок готові; формат `parse_mode` та JSON веде бібліотека.
- Токен стоїть у шляху URL, а .NET приховує в логах лише query: стандартне логування цього `HttpClient` вимкнене (`RemoveAllLoggers`), телеметрія Polly теж.

## Розглянуті варіанти

- Власний `HttpClient` і JSON: без залежності, але типи, помилки і `retry_after` довелося б писати вручну заради одного запиту.
