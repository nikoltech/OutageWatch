# Dtek

`IScheduleSource` implementation on top of the DTEK Odesa site. Plain HTTP gets 403 from Imperva WAF, so this adapter drives a real browser (Playwright for .NET, Chromium).

- Open `https://www.dtek-oem.com.ua/ua/shutdowns`, read the `DisconSchedule.fact` JSON from the page: 12 sub-queues (`GPV1.1`…`GPV6.2`), hours 1–24 with `yes` / `no` / `first` / `second`, `update` time in `dd.MM.yyyy HH:mm`.
- Address outages: the page calls `POST /ua/ajax` with its cookies and CSRF token — make the request inside the page context. Response format is not confirmed yet.
- Detect the WAF challenge page and return a "blocked" result fast, without retries.
- Resilience: Polly retry (3 attempts with jitter) and timeouts for transient failures only.
- Sub-queue and address come from Options (env vars); never hard-code or log them.
- Tests use saved fixtures of real responses, including the WAF page, scrubbed of the owner's sub-queue and address.
