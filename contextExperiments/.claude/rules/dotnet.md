---
paths:
  - "**/*.cs"
  - "**/*.{csproj,props,targets,slnx}"
  - "**/appsettings*.json"
  - "**/Dockerfile*"
---

# .NET

- Options: each component gets only its own `IOptions<T>`, never `IConfiguration`; validate on start. Layers: `appsettings.json` → `appsettings.{Environment}.json` → environment variables.
- Registration: a module registers its own services in its own `AddXxx` extension method; the composition root only calls them. The project decides what a module is: a layer, an adapter or part of a layer.
- Namespaces match folders; file-scoped `namespace`.
- Docker: build from the repo root; when adding a project reference, add its `.csproj` `COPY` line to the restore layer.
