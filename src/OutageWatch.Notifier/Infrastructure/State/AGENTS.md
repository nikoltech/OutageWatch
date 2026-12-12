# State

`IStateStore` implementations: `CheckState` (last `Snapshot`, `FailingSince`, `Alerted`, `BlockedAt`) between runs.

- `State:Enabled` on: `GitHubVariableStateStore` keeps the state in the GitHub Actions repository variable `STATE`; off: `InMemoryStateStore`, every run is the first.
- `StateCodec` owns the format and the encryption, `GitHub/` owns the REST API and the PAT and only calls the codec. The stored value is `base64(nonce | AES-GCM ciphertext | tag)` of a versioned JSON DTO (`StateDto`, version `2`; an older version is unreadable, there is no migration); Domain has no serialization attributes, reading goes through its constructors.
- An unreadable value (other key, not JSON, unknown version, missing field, Domain rejects it) is `null` plus a warning without details, never an exception.
- `HttpClient` from `IHttpClientFactory` with its own pipeline, no Octokit: three requests (`GET`, `PATCH`, `POST`). The adapter turns 5xx into `HttpRequestException` itself, because `HttpClient` throws on no status.
- The variable is never deleted by production code.
- No commits of state, ever.
- The stored value must not reveal the sub-queue or address in plain form.
- Keys: `State__Key`, `State__GitHub__Repository`, `State__GitHub__PAT`; the PAT is only in the `Authorization` header, never in logs; logs hold the action and result, not the value.
