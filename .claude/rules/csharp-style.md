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
- Lines fit 120 characters. A signature or call that does not: one parameter per line; one that fits stays on one line.
- LINQ and builder chains of three or more calls: one call per line.
- Single-expression members are expression-bodied; target-typed `new(...)`; collection expressions `[]`.
- Steps are separated by a blank line; a one-statement `if` has no braces and a blank line after it.
- Public members first, private helpers after.
