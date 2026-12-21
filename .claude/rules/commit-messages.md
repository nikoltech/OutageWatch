# Commit messages

- Conventional Commits: `type(scope): summary`
- Subject: lowercase, imperative, no period, under ~50 chars
- Bullets: `- Thing: what changed` — 2-5 words after the colon
- Cut filler: no "now", "so that", "in order to", "this allows",
  "instead of X" unless X matters
- One line per change, never wrap a bullet
- Add a prose line only when the why cannot be recovered from the diff
- No AI attribution
- One commit per coherent change; split only when parts cannot form one.
- Each commit builds and passes tests on its own; split changes so none depends on a later commit.
