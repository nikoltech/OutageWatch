# AGENTS.md

OutageWatch watches DTEK Odesa outage schedules and sends changes to Telegram, as short run-and-exit jobs on GitHub Actions with Playwright. A small single-purpose service: keep solutions simple.

## Context files

`context/` is in Ukrainian; layer `AGENTS.md` files, code and commits are in English. When a decision changes, update only the file that owns the fact; don't copy it into others.

Always loaded:

@context/project-overview.md

Read when relevant:

- `context/features/NN-<slug>.md` — one spec per stage or feature. The active one matches the current branch `feature/NN-<slug>`; read it before any work on that branch. On `main` there is no active spec: ask which one to work on.
- `context/architecture.md` — layers, dependency rule, cross-layer contracts. Before writing code or deciding where it goes.
- `context/configuration.md` — source of truth for Options, resilience, exit codes. After it changes, bring code and `.md` files in line.
- `context/message-format.md` — message layout per channel. For notification text or formatters.
- `context/research.md` — alternatives already investigated. Only when revisiting source, hosting or messenger.

Each layer folder has its own `AGENTS.md` (see "Інструкції шарів" in `context/architecture.md`). Don't move to the future structure without the owner's decision.

## Specs

A spec is written when its stage starts, not ahead of time; future ideas may sit in `context/features/` as drafts. Sections, in Ukrainian:

- `## Мета` — one or two sentences.
- `## Межі` — "Входить" and "Не входить".
- `## Граничні випадки` — inputs and failures the code must handle; skip if none.
- `## Готово, коли` — checkable acceptance criteria.
- `## Вже зроблено` — progress within this spec only.

No project-wide history file: merged PRs, `git log` and ADRs are the history. A branch edits only its own spec, so parallel branches don't conflict.

## Workflow

1. Branch from `main`: `feature/NN-<slug>`, `fix/<slug>`, `chore/<slug>`. Create the spec on the feature branch if it doesn't exist.
2. Implement only what the spec's "Входить" lists.
3. Build and test locally; commit once both pass.
4. If a problem isn't solved after 2–3 attempts, stop and explain it instead of trying more variants.
5. Close the stage (below), open a PR to `main`. The owner reviews and merges; don't merge, push to `main` or delete branches yourself.

## Closing a stage

A stage is done when its "Готово, коли" items hold and CI is green, not when the agent says so. Before opening the PR:

1. Update "Вже зроблено" in the spec; drop what turned out wrong.
2. Update the owning `context/` file for every decision made during the stage; record risks from "Ризики" that were confirmed or ruled out.
3. Note ADR candidates for stage 6 in `context/architecture.md`.

## Review

When asked to review, check first:

- Privacy: the sub-queue, address or tokens never reach the repo, logs, messages, state, fixtures or test names.
- State: saved only after a successful send; a rerun after a failure doesn't lose or duplicate a notification.
- Source failures: a WAF page or unexpected markup gives a result, not a crash or a false "schedule changed".
- Simplicity: no abstraction the current stage doesn't need.

## Commands

```powershell
dotnet build OutageWatch.slnx
dotnet run --project src/OutageWatch.Notifier
dotnet test --solution OutageWatch.slnx
dotnet test --solution OutageWatch.slnx --filter-method "*<MethodName>"
```

`dotnet test` runs on Microsoft.Testing.Platform (`global.json`): use xUnit filters (`--filter-class`, `--filter-method`), not VSTest `FullyQualifiedName~`. Exit code 8 means zero tests ran.

## Conventions

Code comments and commits follow `.claude/rules/comments.md` and `commit-messages.md` (Claude Code loads them; other agents read them first).
