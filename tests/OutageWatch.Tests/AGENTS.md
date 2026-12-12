# Tests

Single xUnit v3 project for Core and Notifier; folders mirror the source layers (`Domain/`, `Application/`, `Infrastructure/Dtek/` …).

- Domain and Application tests need no I/O: pass "now" explicitly, use fakes for ports.
- DTEK fixtures: the schedule is a real response (`Infrastructure/Dtek/schedule.json`); address responses are made up from the shape, never a real street. Public repo: see the privacy rule in `context/project-overview.md`.
- Browser tests need Chromium, so they are `Explicit` and run only in the Playwright image: `docker compose -f compose.test.yaml run --rm --build offline-test` (recorded page, trait `Browser=offline`) and `live-test` (real site, `Browser=live`, one run per check).
- State store offline tests use responses composed from GitHub's REST documentation, not a recording of a live call: a deliberate exception to `.claude/rules/dotnet/tests.md`, because the code reads one field (`value`) and the rest of the answers have no body; the live test checks the real format.
- The GitHub live test (`Explicit`, trait `GitHub=live`) works only with its own variable `STATE_LIVE_TEST` and deletes it at the end; it reads `State__GitHub__PAT` and `State__GitHub__Repository` from the environment or `.env`: `dotnet test --solution OutageWatch.slnx --explicit on --filter-trait "GitHub=live"`.
- `README.md` is the owner's short guide to running the tests: when the tests, their commands or their `.env` keys change, update it in the same change; keep it brief, for a human, with the key commands.
