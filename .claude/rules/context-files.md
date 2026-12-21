---
paths:
  - "**/AGENTS.md"
  - "**/CLAUDE.md"
  - "context/**"
  - "docs/adr/**"
  - "docs/research/**"
  - ".claude/**"
---

# Context files

- Context lives only in project files; never rely on personal or global agent settings.
- Keep a line only if an agent reading `AGENTS.md` would act wrongly without it, or it is a project fact not derivable from code or git in a few steps. Drop agent defaults, repeats of a parent node or base file, and example lists that read as exhaustive.
- An always-loaded file holds only what every session needs; the rest goes to an on-demand file behind a pointer.
- Shared layer (`AGENTS.md`, `context/`, `docs/adr/`, `docs/research/`) is complete on its own. Claude layer (`CLAUDE.md`, `.claude/`) only adds Claude Code mechanics: imports, `paths:`, settings, skills, subagents.
- A layer is a folder with its own boundary and outward contracts; a folder that only groups files inside a layer is not one. A layer folder has its own `AGENTS.md` and a `CLAUDE.md` holding only `@AGENTS.md`; create both with the layer and add it to «Шари» in `architecture.md`. `architecture.md` holds only what is needed before entering a layer: its role, boundaries and outward contracts; the rest goes to the layer's `AGENTS.md`.
- Every on-demand file has a pointer in an always-loaded file (`AGENTS.md`, `project-overview.md` or a layer's `AGENTS.md`) naming the action that triggers reading it, not "when relevant".
- A file is imported (`@path`) in one place only; elsewhere it is referenced in backticks.
- Hot files — always loaded, matching frequent paths, or pointer-only — hold rules, not reasons: no rationale or examples beyond what disambiguates; rationale goes to an ADR.
