# Dtek

`IScheduleSource` implementation on top of the DTEK Odesa site. Plain HTTP gets 403 from Imperva WAF, so this adapter drives a real browser (Playwright for .NET, Chromium).

- Open the page from Options `Url` (default in `appsettings.json`), read the `DisconSchedule.fact` JSON from the page: 12 sub-queues (`GPV1.1`…`GPV6.2`), hours 1–24 with `yes` / `no` / `first` / `second`, `update` time in `dd.MM.yyyy HH:mm`. Take only the house's sub-queues.
- `DisconSchedule` is a top-level binding, not a `window` property. The page sometimes comes without `fact` while other fields are there (likely mid-update): return `ScheduleMissing`; the use case decides what it means.
- Address outages: the page calls `POST /ua/ajax` with its cookies and CSRF token — make the request inside the page context. Body built by `AddressRequest` from Options `City` and `Street`: `method=getHomeNum` plus `data[0]` `city` and `data[1]` `street`, names as in the site's suggestions; no house number. The response holds the whole street: `data` keyed by house number exactly as in DTEK's base (`22/а`, `22А,24`, `б/н`), each with the current outage and `sub_type_reason` (the house's sub-queues, one or more). Shape: `features/00-feasibility.md`.
- Block images, fonts and media; never scripts: the WAF check and the schedule live in them.
- Never disguise the browser or get around the WAF: no User-Agent spoofing, stealth plugins or challenge solving. When blocked, return `Blocked`.
- Pick the house by its exact DTEK key: Options `House` without the `DtekOptions.HousePrefix` (`house:`); key missing from the response → `Failed(house_missing)`.
- Failure codes are declared in `DtekFailure.cs`, which lists the temporary (`Unavailable`) ones; any other code is permanent (`Failed`). Parsers return the code and, for `bad_date`, the rejected date string.
- The schedule time zone is `ScheduleTime.ZoneId`, passed to the parsers.
- Resilience telemetry is off for this adapter and `RawPage.ToString` hides its content: attempt results and exception messages would put the address response and the sub-queues in the log.
