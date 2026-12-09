# Dtek

`IScheduleSource` implementation on top of the DTEK Odesa site. Plain HTTP gets 403 from Imperva WAF, so this adapter drives a real browser (Playwright for .NET, Chromium).

- Open `https://www.dtek-oem.com.ua/ua/shutdowns`, read the `DisconSchedule.fact` JSON from the page: 12 sub-queues (`GPV1.1`…`GPV6.2`), hours 1–24 with `yes` / `no` / `first` / `second`, `update` time in `dd.MM.yyyy HH:mm`.
- `DisconSchedule` is a top-level binding, not a `window` property. The page sometimes comes without `fact` while other fields are there (likely mid-update): skip the run, not a breakage.
- Address outages: the page calls `POST /ua/ajax` with its cookies and CSRF token — make the request inside the page context. Body: `method=getHomeNum` plus `data[0]` `city` and `data[1]` `street`, names as in the site's suggestions; no house number. The response holds the whole street: `data` keyed by house number exactly as in DTEK's base (`22/а`, `22А,24`, `б/н`), each with the current outage and `sub_type_reason` (one or two sub-queues). Shape: `features/00-feasibility.md`.
- Pick the house by its exact DTEK key from Options; if the key is missing from the response, report a breakage.
- Detect the WAF challenge page and return a "blocked" result fast, without retries.
- Resilience: Polly retry (3 attempts with jitter) and timeouts for transient failures only.
- Sub-queue and address come from Options (env vars); never hard-code or log them.
- Tests: the schedule fixture is a real response; the address response sample is made up from the shape, never a real street.
