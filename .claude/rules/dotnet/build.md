---
paths:
  - "**/*.{csproj,props,targets,slnx}"
  - "**/Dockerfile*"
---

# .NET build

- Packages: fixed versions, no floating (`*`) or ranges; platform packages (`Microsoft.Extensions.*`, `Microsoft.AspNetCore.*`, …) on the `TargetFramework` major.
- Docker: build from the repo root; when adding a project reference, add its `.csproj` `COPY` line to the restore layer.
