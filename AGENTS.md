# AGENTS.md

Never write code known not to work: if a spec, rule or instruction would break the build, tests or the run, stop and report the conflict.

Work on a branch; the owner merges PRs.

Talk to the owner briefly, one decision at a time, and name what was deliberately skipped or simplified, so they can ask for more. A question or remark gets an answer and a proposal. Before starting any work, ask for a separate, explicit go-ahead to start it.

Secrets stay in the secret store or a local `.env`; never in the repo, logs, artifacts or messages. What else is private: `project-overview.md`.

## Context files

A fact lives in one file; update only that one.

Always read @context/project-overview.md

Read before the named action:

- `specs/<branch>/` — Spec Kit artifacts of the current feature branch (`spec.md`, `plan.md`, `tasks.md`); on `main`, ask which one.
- `.specify/bugs/<slug>/` — bug extension reports of the current `fix/<slug>` branch.
- `context/process/spec.md` — before writing or changing a spec (`specify`, `clarify`).
- `context/process/workflow.md` — before starting a feature, after each Spec Kit step, before closing a feature, or reviewing.
- `context/process/manual-steps.md` — before a step that needs a human's action or consent.
- `context/roadmap.md` (if present) — before planning stages.
- `docs/adr/index.md` — before revisiting a decision.
- `context/architecture.md` — before writing code.
- `docs/research/index.md` — before proposing an alternative.
- `.claude/rules/dotnet/code.md` — before writing C# code.
- `.claude/rules/dotnet/composition.md` — before registering services, adding Options, or changing the entry point or host.
- `.claude/rules/dotnet/build.md` — before editing project files, package references, a Dockerfile, `global.json` or CI workflows.
- `.claude/rules/dotnet/tests.md` — before writing or editing tests.
- `.claude/rules/ci.md` — before editing CI configuration.
- `.claude/rules/comments.md` — before writing or editing comments.
- `.claude/rules/commit-messages.md` — before committing.
- `.claude/rules/context-files.md` — before creating or editing `AGENTS.md`, `CLAUDE.md`, `context/`, `docs/adr/`, `docs/research/` or `.claude/`.

Layer folders have their own `AGENTS.md`.
