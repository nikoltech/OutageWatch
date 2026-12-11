# 0003. .NET 10 і Playwright

## Статус

Ухвалено

## Контекст

Сайт ДТЕК захищений Imperva (Incapsula): звичайний HTTP-запит отримує 403 з JS-перевіркою (`docs/research/dtek-source.md`).

## Рішення

.NET 10 — LTS, підтримка до листопада 2028; Playwright for .NET (Chromium).

## Наслідки

Для запуску потрібен браузер: образ на базі Playwright (ADR 0004).

## Розглянуті варіанти

- HttpClient: 403 від WAF.
