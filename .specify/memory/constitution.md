# OutageWatch Constitution

This constitution is an index. Each principle states its intent and points to the file that holds
the rules; the rules live only there.

## Core Principles

### I. Working Code, No Tolerated Violations

Code known not to work MUST NOT be written; a conflict between an instruction and a working build,
tests or run is reported, not worked around. A rule deviation exists only with a recorded reason.
Rules: `AGENTS.md`, `.claude/rules/dotnet/code.md`.

### II. Simplicity

Every solution MUST be the simplest one that serves the single purpose of the service, within the
free-hosting and minimal-token limits. Rules: `context/project-overview.md` (section «Обмеження»).

### III. Privacy and Secrets

Secrets and private data MUST NOT appear in the repository, logs, artifacts or messages.
Rules: `AGENTS.md`, `context/privacy.md`.

### IV. Code and Composition

C# code, service composition, builds and comments MUST follow the project rules.
Rules: `.claude/rules/dotnet/code.md`, `.claude/rules/dotnet/composition.md`,
`.claude/rules/dotnet/build.md`, `.claude/rules/comments.md`.

### V. Tests

Tests MUST be deterministic and offline, except the explicit live checks the spec asks for.
Rules: `.claude/rules/dotnet/tests.md`.

## Constraints

Stack, hosting limits and architecture are defined in `context/project-overview.md`,
`context/architecture.md` and the decisions in `docs/adr/index.md`.

## Development Workflow

Work happens on a branch, the owner merges PRs, and each piece of work starts only after the
owner's explicit go-ahead. Rules: `AGENTS.md`, `context/process/workflow.md`,
`.claude/rules/commit-messages.md`, `.claude/rules/ci.md`.

## Governance

- A referenced source file wins over this constitution; on conflict, fix the constitution.
- Amend it only when a principle or a source file is added, removed or renamed; never copy rules
  into it.
- Versioning follows semver: MAJOR for a removed or redefined principle, MINOR for an added
  principle or section, PATCH for wording.
- Plans and reviews check compliance through the referenced files.

**Version**: 1.0.0 | **Ratified**: 2026-12-21 | **Last Amended**: 2026-12-21
