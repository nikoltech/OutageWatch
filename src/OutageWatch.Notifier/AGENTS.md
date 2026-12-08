# Notifier (composition root)

Console app that runs one check and exits. `Program.cs` only wires things up; logic lives in Core and adapters.

- Host: `Host.CreateApplicationBuilder`; resolve `ICheckSchedule`, run it once, exit. Never call `host.RunAsync()`. Cancellation token with a ~5 min timeout.
- Registration: each layer / adapter exposes `AddXxx(config)`; `Program.cs` just calls them.
- Options: each component gets only its own `IOptions<T>`, never `IConfiguration`; validate on start. Layers: `appsettings.json` → `appsettings.{Environment}.json` → env vars / GitHub Secrets.
- Exit codes: non-zero only on an unhandled exception; expected failures (WAF, Telegram after retries) exit 0.
- Logging: no personal data; the address is masked by a logging filter.
- Docker: build from the repo root with `docker build -f src/OutageWatch.Notifier/Dockerfile -t outagewatch-notifier .`; when adding a project reference, add its `.csproj` `COPY` line to the Dockerfile restore layer.

Full config and resilience rules: `context/configuration.md`.
