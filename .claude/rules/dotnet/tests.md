---
paths:
  - "**/tests/**"
  - "**/*Tests/**"
---

# .NET tests

- Layout: a test project mirrors the production folders and namespaces; shared helpers in `TestSupport/`; tests of cross-cutting invariants in `Architecture/`.
- Class: `<Type>Tests`; `<Type><Aspect>Tests` when one type's tests split by aspect.
- Method: `Member_Condition_Expected`; API tests `Action_Condition_Expected`.
- Body: arrange, act and assert as blocks separated by a blank line; no `// Arrange` comments.
- Data: named constants over magic values; fixed dates and time zones chosen for the edge case (DST, midnight); no result depends on when the test runs.
- Invariants a refactor could break silently (registration order, lifetimes, migrations, conventions) get a test in `Architecture/` whose docstring says what breaks without it.
- Integration tests run the real host against a real database; mocks only in unit tests and only for ports.
- Assertions: plain xUnit, no assertion libraries.
