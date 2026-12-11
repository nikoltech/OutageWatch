---
paths:
  - "**/*.{csproj,props,targets,slnx}"
  - "**/Dockerfile*"
  - "**/global.json"
  - ".github/workflows/**"
  - "**/.gitlab-ci.yml"
  - "**/azure-pipelines*.yml"
  - "**/bitbucket-pipelines.yml"
  - "**/Jenkinsfile"
  - "**/buildspec*.yml"
  - "**/cloudbuild.y*ml"
  - ".circleci/**"
---

# .NET build

- Packages: fixed versions, no floating (`*`) or ranges; platform packages (`Microsoft.Extensions.*`, `Microsoft.AspNetCore.*`, …) on the `TargetFramework` major.
- Docker: build from the repo root; the restore layer copies restore inputs by pattern (`COPY --parents global.json **/*.csproj **/Directory.Build.props ./`), never a hand-kept list, and later steps run with `--no-restore`.
- SDK: pinned in `global.json` (`rollForward: latestPatch`); CI reads it.
