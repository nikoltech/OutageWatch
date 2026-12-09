# Tests

Single xUnit v3 project for Core and Notifier; folders mirror the source layers (`Domain/`, `Application/`, `Infrastructure/Dtek/` …).

- Run: `dotnet test --solution OutageWatch.slnx`; one test: `--filter-method "*<MethodName>"`. VSTest `--filter` syntax does not apply.
- Domain and Application tests need no I/O: pass "now" explicitly, use fakes for ports.
- DTEK fixtures: the schedule is a real response (`Infrastructure/Dtek/schedule.json`); address responses are made up from the shape, never a real street. Public repo: see the privacy rule in `context/project-overview.md`.
