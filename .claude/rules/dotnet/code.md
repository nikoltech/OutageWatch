---
paths:
  - "**/*.cs"
---

# C# code

- Contracts: depend on a declaration and its docs, not on the implementation; reading it to understand is fine, but no unconditional casts to undeclared types or reflection into non-public members. If that is not enough: a check with a fallback, a redesign or a question, and the findings go into the spec; never silence the compiler.
- Code is correct for every valid input and call order, not only for today's data and callers; "harmless here" is not a reason to keep a flaw.
- A deviation from these rules exists only with a recorded reason: an ADR, a `Q…` item in the spec, or a comment at the spot.
- Namespaces match folders; file-scoped `namespace`.
- Folders: a folder keeps only its own level; a nested service or concern gets its own subfolder; what one module alone uses lives in that module's folder. Names inside do not repeat the folder's name unless the short one is ambiguous where it is used.

## Style

Match the surrounding code; these hold where it is silent.

- Lookups: `Find…` returns null when absent; `Get…` throws.
- Guards: `?? throw new XxxException(...)` on the assignment; exception messages are full sentences naming the offending id or value, unless it is private (`context/privacy.md`).
- Public members that throw document it: `/// <exception cref="…">` with the condition.
- Dependencies through a primary constructor; implementations `internal`, contracts `public`.
- Literal `bool` and look-alike arguments are named: `isNonStop: true`.
- `CancellationToken ct`.
- Keep the screen sparse: a signature that fits about 120 characters stays on one line, whatever the parameter count. A longer line may stay when breaking it would leave more brackets than meaning.
- One that does not: one parameter per line. The subject (`this` parameter, `request`, the id the method is about) stays on the first line; peers of equal weight, parameters with attributes, or a long return type — all start on a new line.
- LINQ and builder chains of three or more calls: one call per line.
- Single-expression members are expression-bodied; target-typed `new(...)`; collection expressions `[]` where the default constructor fits.
- Steps are separated by a blank line; a one-statement `if` without `else` has no braces and a blank line after it.
- Public members first, private helpers after.

## Readability

Spare the reader's cognitive load (KISS): as little to hold in mind as possible, neither cryptic nor boilerplate.

- An abstraction earns its place (YAGNI): a contract between layers, a second implementation, or an I/O boundary tests replace. No pass-through wrappers, single-use interfaces, layers that only forward, or unused parameters, overloads and options.
- Reuse (DRY): search for an existing helper or type before adding one.
- Extract a method or variable when it gives the reader a name they need, such as a compound condition or a step of a long method; not to shorten code or for symmetry. Early returns over nesting.
- Keep what changes together in one place.
- Conventional over clever (least astonishment): the framework's built-in or a well-known pattern before a custom mechanism, a rare language feature or an unusual structure; a departure needs a reason the reader can find (comment or ADR).
- Defensive programming: do not assume that received data or the current state is valid, unless a step made for validation guarantees it. Check it once per class, before the logic uses it. Reject what is impossible in the domain, or contradicts itself or what is already known, not what is merely empty or unusual. Never silently treat a missing or unreadable value as empty. If the domain does not settle a limit, accept the value and state the assumption; a rare exception widens a limit, it does not remove it. Follow the project's way of placing checks and reporting failures. Never skip a needed check to keep the code short; keep checks apart from the logic, so the logic reads at a glance.
- Validation steps: when the project has one, such as a pipeline, read what it checks for this very operation and do not repeat it. A missing check of the request itself goes into that step; a check that needs loaded data or the current state stays in the class that works with them; a rule an object must always keep stays in the object. Without such a step a guard in the method is enough: do not build one for a single check.
- Catch only to handle, translate or add context.
- Time: inject `TimeProvider` for clock reads, delays and timeouts (`Task.Delay(…, timeProvider)`, Polly's `TimeProvider`); never `DateTime.Now`, `Task.Delay` or `Thread.Sleep` on the system clock.
- Banned APIs: if the build bans symbols (`BannedSymbols.txt`), an `RS0030` error means use the replacement its message names; never suppress it (`#pragma`, `NoWarn`, `SuppressMessage`) or edit the list to make the build pass.
- Concise, not dense: the shorter form while it reads at a glance; when an expression gets dense, name its parts rather than unroll it.

## Unknowns

- Before writing code, find what the task leaves open: how a source can mislead beyond a single bad value (stale, repeated, out of order, partial, changed in shape), the limits and rare valid cases of the domain, what the configuration and infrastructure guarantee. Look in the spec, then in the project's documents and code.
- A gap may be accidental or deliberate; never fill it silently. If one answer is safer and a mistake is cheap to undo, take it and state the assumption. Ask the user before writing code only when a wrong guess is costly or hard to undo, such as money, lost data, security or a public contract; give a recommended answer.
- What the user has settled is recorded in the spec and not asked again.
