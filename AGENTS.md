# AGENTS.md

A small single-purpose service: keep solutions simple. Work on a branch; the owner merges PRs.

## Context files

`context/` is in Ukrainian; layer `AGENTS.md` files, code and commits are in English. A fact lives in one file; update only that one.

@context/project-overview.md

Read when relevant:

- `context/features/NN-<slug>.md` — spec of the current branch `feature/NN-<slug>`; on `main`, ask which one.
- `context/workflow.md` — specs, branches, closing a stage, review. Before starting or closing a stage, or reviewing.
- `context/manual-steps.md` — where a human must act or consent. Before a step that needs one.
- `context/roadmap.md` — stage plan, risks, open questions. When planning.
- `context/decisions.md` — decisions taken. Before revisiting hosting, stack, Docker, state or messenger.
- `context/architecture.md` — layers, dependency rule, contracts. Before writing code.
- `context/configuration.md` — Options, resilience, exit codes. After it changes, bring code in line.
- `context/message-format.md` — message layout per channel.
- `context/research.md` — rejected alternatives.

Layer folders have their own `AGENTS.md`.

## Commands

```powershell
dotnet build OutageWatch.slnx
dotnet run --project src/OutageWatch.Notifier
dotnet test --solution OutageWatch.slnx
dotnet test --solution OutageWatch.slnx --filter-method "*<MethodName>"
```

Tests run on Microsoft.Testing.Platform: use xUnit filters, not VSTest `FullyQualifiedName~`. Exit code 8 means zero tests ran.

## Conventions

Comments and commits: `.claude/rules/comments.md`, `commit-messages.md`.
