# AGENTS.md

Guidance for AI coding agents working in this repository.

OutageWatch watches DTEK Odesa outage schedules and sends changes to Telegram, as short run-and-exit jobs on GitHub Actions with Playwright.

## Context files

Project context lives in `context/` (Ukrainian). It is split so you load only what the task needs; update the relevant file when a decision changes.

Always loaded:

@context/project-overview.md
@context/current-feature.md

Read when relevant:

- `context/architecture.md` — layer map, dependency rule, what each layer is for, cross-layer contracts, namespaces. Before writing code, choosing a layer, or making a decision that spans layers.
- `context/configuration.md` — Options, config layers, resilience, exit codes. When working with configuration or making a decision that depends on it.
- `context/message-format.md` — reference message layout and per-channel rendering. When working on notification text or a channel formatter.
- `context/research.md` — sources and alternatives already investigated. Only when revisiting a decision about data source, hosting or messenger.

Each layer and adapter folder has its own `AGENTS.md` with details needed only inside it (see "Інструкції шарів" in `context/architecture.md`); a new layer or adapter gets its own `AGENTS.md` and `CLAUDE.md` with `@AGENTS.md`.

Work goes stage by stage: show each stage to the owner before starting the next; update `context/current-feature.md` when a stage changes.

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

## Code and commit conventions

Follow the rules in `.claude/rules/`: `comments.md` (when and how to write code comments; its `paths` frontmatter lists the file types it covers) and `commit-messages.md`. Claude Code loads them automatically; other agents should read them before writing code or commits.
