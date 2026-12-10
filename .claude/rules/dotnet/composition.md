---
paths:
  - "**/*.cs"
  - "**/*.{csproj,props,targets,slnx}"
  - "**/appsettings*.json"
  - "**/Dockerfile*"
---

# .NET

- Contracts: depend on a declaration and its docs, not on the implementation; reading it to understand is fine, but no unconditional casts to undeclared types or reflection into non-public members. If that is not enough: a check with a fallback, a redesign or a question, and the findings go into the spec; never silence the compiler.
- Options: each component gets only its own `IOptions<T>`, never `IConfiguration`; validate on start. Layers: `appsettings.json` → `appsettings.{Environment}.json` → environment variables.
- Registration: a module registers its own services in its own `AddXxx`; each layer also offers an aggregate method named after it (`AddInfrastructure`; with several infrastructure layers, `Add<Area>Infrastructure` each), and per-module methods stay public for selective wiring. An `AddXxx` takes configuration only if its module binds options. The composition root only calls them. The project decides what a module is. Registration methods live in `static class DependencyInjection` (`DependencyInjection.cs`) in the module's folder; namespaces tell them apart.
- Lifetimes follow the unit of work: the composition root runs it inside `CreateAsyncScope()` unless the framework scopes it (e.g. per request); services holding per-run state or resources are scoped. `await using` for the scope, `using` for the host (`IHost` declares only `IDisposable`). `ValidateScopes` and `ValidateOnBuild` in every environment. A service depends only on services that live at least as long; every composition root has a test that checks each singleton's constructor for captive dependencies (lifestyle mismatch), since `ValidateScopes` misses transients. A singleton that starts units of work itself (background worker, timer, consumer) opens a scope per unit; any other singleton needing a scoped service has the wrong lifetime.
- Top-level failure: catch it in the entry point and report through the host logger when it exists, else stderr: exception type and stack trace, inner exceptions included; never a message the code did not write itself, as it may carry secrets.
- A shared concern shares values, not instances: each module registers its own named resources (resilience pipelines, HttpClients, options sections), named after the module and operation.
- Packages: fixed versions, no floating (`*`) or ranges; platform packages (`Microsoft.Extensions.*`, `Microsoft.AspNetCore.*`, …) on the `TargetFramework` major.
- Namespaces match folders; file-scoped `namespace`.
- Docker: build from the repo root; when adding a project reference, add its `.csproj` `COPY` line to the restore layer.
