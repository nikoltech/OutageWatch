---
paths:
  - "**/AGENTS.md"
  - "**/CLAUDE.md"
  - "context/**"
  - ".claude/**"
---

# Context files

- Context lives only in project files; never rely on personal or global agent settings.
- Keep a line only if an agent reading `AGENTS.md` would act wrongly without it, or it is a project fact not derivable from code or git in a few steps. Drop agent defaults, repeats of a parent node or base file, and example lists that read as exhaustive.
- An always-loaded file holds only what every session needs; the rest goes to an on-demand file behind a pointer.
- Shared layer (`AGENTS.md`, `context/`) is complete on its own. Claude layer (`CLAUDE.md`, `.claude/`) only adds Claude Code mechanics: imports, `paths:`, settings, skills, subagents.
- Base files hold no project-specific names, paths or domain terms. A project fills a base file's empty sections or adds its own files; it states a deviation as an override of the named base section, without restating it.
- A layer folder has its own `AGENTS.md` and a `CLAUDE.md` holding only `@AGENTS.md`; create both with the layer and add it to «Шари» in `architecture.md`. `architecture.md` holds only what is needed before entering a layer: its role, boundaries and outward contracts; the rest goes to the layer's `AGENTS.md`.
- Every on-demand file has a pointer in an `AGENTS.md` naming the action that triggers reading it, not "when relevant".
