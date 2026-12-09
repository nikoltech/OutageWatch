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
- Shared layer (`AGENTS.md`, `context/`) is complete on its own. Claude layer (`CLAUDE.md`, `.claude/`) only adds Claude Code mechanics: imports, `paths:`, settings, skills, subagents.
- Base files hold no project-specific names, paths or domain terms. A project fills a base file's empty sections or adds its own files; it states a deviation as an override of the named base section, without restating it.
- Every on-demand file has a pointer in an `AGENTS.md` naming the action that triggers reading it, not "when relevant".
- When closing a stage, measure the always-loaded branch (root, imports, deepest layer file); if it grew, revise.
- Revise top-down (base, root, layers): mark each line default, repeat, fact, rule or stale; delete the first two, fix stale in its single home.
