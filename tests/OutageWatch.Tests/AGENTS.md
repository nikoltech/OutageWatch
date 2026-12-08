# Tests

Single xUnit v3 project for Core and Notifier; folders mirror the source layers (`Domain/`, `Application/`, `Infrastructure/Dtek/` …).

- Run: `dotnet test --solution OutageWatch.slnx`; one test: `--filter-method "*<MethodName>"`. VSTest `--filter` syntax does not apply.
- Domain and Application tests need no I/O: pass "now" explicitly, use fakes for ports.
- DTEK fixtures are saved real responses (including the WAF page) with the owner's sub-queue and address removed; this is a public repo.
