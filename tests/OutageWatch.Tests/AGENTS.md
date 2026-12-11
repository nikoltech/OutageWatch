# Tests

Single xUnit v3 project for Core and Notifier; folders mirror the source layers (`Domain/`, `Application/`, `Infrastructure/Dtek/` …).

- Domain and Application tests need no I/O: pass "now" explicitly, use fakes for ports.
- DTEK fixtures: the schedule is a real response (`Infrastructure/Dtek/schedule.json`); address responses are made up from the shape, never a real street. Public repo: see the privacy rule in `context/project-overview.md`.
- Browser tests need Chromium, so they are `Explicit` and run only in the Playwright image: `docker compose -f compose.test.yaml run --rm --build offline-test` (recorded page, trait `Browser=offline`) and `live-test` (real site, `Browser=live`, one run per check).
