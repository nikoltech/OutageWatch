---
paths:
  - "**/*.cs"
---

# C# style

Match the surrounding code; these hold where it is silent.

- Lookups: `Find…` returns null when absent; `Get…` throws.
- Guards: `?? throw new XxxException(...)` on the assignment; exception messages are full sentences naming the offending id or value.
- Public members that throw document it: `/// <exception cref="…">` with the condition.
- Dependencies through a primary constructor; implementations `internal`, contracts `public`.
- Literal `bool` and look-alike arguments are named: `isNonStop: true`.
- `CancellationToken ct`.
- Keep the screen sparse: a signature that fits about 120 characters stays on one line, whatever the parameter count. A longer line may stay when breaking it would leave more brackets than meaning.
- One that does not: one parameter per line. The subject (`this` parameter, `request`, the id the method is about) stays on the first line; peers of equal weight, parameters with attributes, or a long return type — all start on a new line.
- LINQ and builder chains of three or more calls: one call per line.
- Single-expression members are expression-bodied; target-typed `new(...)`; collection expressions `[]`.
- Steps are separated by a blank line; a one-statement `if` has no braces and a blank line after it.
- Public members first, private helpers after.
