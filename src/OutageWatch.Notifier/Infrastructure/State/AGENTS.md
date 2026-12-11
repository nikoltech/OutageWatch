# State

`IStateStore` implementation (`RepoVariableStateStore`): `CheckState` (last `Snapshot`, `FailingSince`, `Alerted`) kept in the GitHub Actions repository variable `STATE`.

- Encrypted with AES-GCM; key `STATE_KEY` from Secrets (locally from `.env`).
- Written through the GitHub API with a PAT from Secrets.
- No commits of state, ever.
- The stored value must not reveal the sub-queue or address in plain form.
- The mechanism is not finalised yet (owner's note) — confirm details before implementing.
