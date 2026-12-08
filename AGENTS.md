# AGENTS.md

Guidance for AI coding agents working in this repository.

## Project

OutageWatch checks DTEK Odesa outage schedules (one sub-queue) and outages at one address every 15 min, 07:00–23:00 Europe/Kyiv, and sends changes to Telegram. Runs as short "run-and-exit" jobs on GitHub Actions with Playwright (Chromium), because plain HTTP is blocked by Imperva WAF (403).

**Source of truth for decisions, architecture and the work plan: [context/OutageWatch-decisions.md](context/OutageWatch-decisions.md)** (Ukrainian). Read it before non-trivial work; update it when a decision changes. Work goes stage by stage (section 7): show each stage to the owner before starting the next.

## Structure

Section 4.1 of the decisions doc (YAGNI):

- `src/OutageWatch.Core` — folders `Domain/`, `Application/` (use case + ports); no project or package references, so the compiler guards the boundary.
- `src/OutageWatch.Notifier` — console app; `Program.cs` composition root + adapters in `Infrastructure/Dtek|Telegram|State`. References only Core. Adapters must not reference each other.
- `tests/OutageWatch.Tests` — the single test project (xUnit v3), references Core and Notifier.
- `docs/adr/` — architecture decision records (written at stage 6; topics listed under "ADR" in section 4.2 of the decisions doc).

Folders appear with the first code; projects currently contain no code beyond `Program.cs`. Section 4.2 (separate Domain/Application/Infrastructure projects, 3 test projects) is a future layout — don't move to it unless the owner asks; that move requires syncing namespaces.

Namespaces match real folders (e.g. `OutageWatch.Core.Domain`, `OutageWatch.Notifier.Infrastructure.Dtek`), file-scoped. Don't change `RootNamespace`.

## Commands

Targets `net10.0`; solution in XML format (`OutageWatch.slnx`).

```powershell
dotnet build OutageWatch.slnx
dotnet run --project src/OutageWatch.Notifier
dotnet test --solution OutageWatch.slnx
dotnet test --solution OutageWatch.slnx --filter-method "*<MethodName>"
docker build -f src/OutageWatch.Notifier/Dockerfile -t outagewatch-notifier .
```

`global.json` switches `dotnet test` to Microsoft.Testing.Platform mode (required for xUnit v3 on .NET 10+ SDK), so use `--solution`/`--project` and xUnit filters (`--filter-class`, `--filter-method`), not the VSTest `FullyQualifiedName~` syntax. Exit code 8 means zero tests ran. `TestResults/` (MTP's default output, created in the working directory) stays local and git-ignored; CI (stage 6) must pass `--results-directory` explicitly and upload it as a workflow artifact.

Docker context is the repo root; the Dockerfile restore layer copies each `.csproj` explicitly, so add a `COPY` line when Notifier gets a new project reference.

## Key design rules (from the decisions doc)

- Ports in Application: `IScheduleSource` (returns `SourceResult<Snapshot>`: success / WAF-blocked / parse error — a result, not an exception), `IStateStore`, `INotifier`, `IMessageFormatter` (per channel: Telegram HTML, WhatsApp/Viber `~strike~` `*bold*` markup). Orchestrated by `CheckScheduleUseCase`; `HealthPolicy` sends exactly one "source down" and one "recovered" message.
- State is saved **only after a successful send** (idempotency). Stored AES-GCM-encrypted in GitHub repo variable `STATE` (key `STATE_KEY` in Secrets), written via API with a PAT. No automatic commits of state or images, ever.
- `SnapshotDiff.Compare` is a pure function; diff at **interval** level (hours `yes/no/first/second` merged into intervals, `first/second` give :30 boundaries), so messages can show "was until 20:00".
- Host: `Host.CreateApplicationBuilder` + DI; each layer/adapter exposes `AddXxx(config)`; `Program.cs` only calls them. Runs one check and exits — no `host.RunAsync()`; cancellation timeout ~5 min.
- Options pattern: each component gets only its own `IOptions<T>` (never `IConfiguration`), validated on start. Layers: `appsettings.json` → `appsettings.{Environment}.json` → env vars / GitHub Secrets. Telegram has an `Enabled` flag.
- Polly retry: 3 attempts with jitter, timeouts, fast exit on WAF page.
- Exit code non-zero **only** on unhandled exceptions; expected failures (WAF, Telegram failure after retries) exit 0.
- Bot is one-way: no `/schedule` command, no "Refresh" button; only WhatsApp (`wa.me/?text=`) and Viber (`viber://forward?text=`) forward links.

## Code and commit conventions

Follow the rules in `.claude/rules/`: `comments.md` (when and how to write code comments; its `paths` frontmatter lists the file types it covers) and `commit-messages.md`. Claude Code loads them automatically; other agents should read them before writing code or commits.

## Privacy (public repo)

Sub-queue, address and bot token live only in env vars (GitHub Secrets / local `.env`, git-ignored). Never put them in code, fixtures, logs, messages, state or images. The address is masked by a logging filter.
