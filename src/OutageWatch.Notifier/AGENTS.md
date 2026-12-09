# Notifier (composition root)

Console app that runs one check and exits. `Program.cs` only wires things up; logic lives in Core and adapters.

- Host: `Host.CreateApplicationBuilder`; resolve `ICheckSchedule`, run it once, exit. Never call `host.RunAsync()`. Cancellation token with a ~5 min timeout.
- Logging: no personal data; the address is masked by a logging filter.
- Docker: build from the repo root with `docker build -f src/OutageWatch.Notifier/Dockerfile -t outagewatch-notifier .`; when adding a project reference, add its `.csproj` `COPY` line to the Dockerfile restore layer.

Full config and resilience rules: `context/configuration.md`.
