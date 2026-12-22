# Patterns

Source: [refactoring.guru catalog](https://refactoring.guru/design-patterns/catalog) (each pattern lives at `/design-patterns/<name>`; read its "Applicability" and "Pros and Cons" when unsure) and [code smells](https://refactoring.guru/refactoring/smells). A pattern is justified by a pressure that exists now. Use its name in code only when it helps the reader.

## Worth knowing well

| Pattern | Use when | Lighter form to try first | Cost |
|---|---|---|---|
| **Strategy** | Several algorithms are swapped at runtime, each with its own dependencies or tests | `switch` expression, or a `Func`/function parameter | A type per variant; callers must know how to pick |
| **Adapter** | A third-party API (payment, e-mail, storage) should not leak its types into the domain | Call the SDK directly if it is used in one place | Mapping code to maintain |
| **Facade** | Several callers repeat the same sequence over a complex subsystem | A private method | Grows into a god class |
| **Decorator** | Cache, retry or logging must wrap an interface without changing it, in combinations | Put the line inside the method; platform pipelines (`HttpClient` handlers, middleware) | Order matters; harder to debug |
| **Factory Method / factory** | Creation depends on runtime data or has real rules | Constructor, or a static `Create` that validates | Hides which type is created |
| **Builder** | Assembling a valid object takes several conditional steps; test data | Object initializer, named arguments, `record` + `with` | Duplicates the object's fields |
| **State** | Behavior *and* allowed transitions differ by status across many methods | Enum + one transition table or `switch` | A class per state |
| **Observer / events** | The publisher truly must not know its reactions | Call the second step directly | Hidden flow; failure and ordering need a policy |
| **Chain of Responsibility** | Ordered steps that can stop processing, varying by configuration | A list of functions in a loop; ASP.NET middleware | A request can fall through unhandled |
| **Command** | Work is stored, queued, retried or undone | A method call | Serialization and versioning |
| **Composite** | The data really is a tree handled uniformly (menus, categories, org units) | A recursive function over a node type | Leaf-only operations look odd |
| **Template Method** | A fixed skeleton whose steps vary, in a stable hierarchy | A function receiving the varying step | Inheritance coupling |

## Usually already solved

| Pattern | Use instead |
|---|---|
| Singleton | DI singleton lifetime. It must be thread-safe and must not capture scoped services such as a `DbContext`. |
| Mediator (in-process request bus) | Use case classes called directly |
| Iterator | `yield return`, `IAsyncEnumerable`, generators |
| Prototype | `record` + `with`, object spread |
| Visitor | Pattern-matching `switch`; discriminated unions in TS |
| Proxy | Decorator, or what the framework already offers |
| Abstract Factory, Bridge, Flyweight, Memento | Rare in business applications; read the catalog page and pass the gate first |

## Application-level

- **Use case**: the unit of application behavior. Shape in [dotnet.md](dotnet.md).
- **Repository**: follow the repo. Where none exists, `DbContext` is already a repository and unit of work; add one for complex reused queries or a real domain boundary. Expose intent (`GetActiveByCustomer`) and keep `IQueryable` inside.
- **Result vs exception**: expected business failures return a result where the repo does so; exceptions are for broken invariants and infrastructure failures.
- **Outbox**: when a database write and a message must both happen. Costs a table, a dispatcher and idempotent consumers. If losing the message is acceptable, send after commit.

## Choosing between a switch and polymorphism

One `switch` over a closed set is good code: everything is visible in one place. Move to polymorphism when the same `switch` repeats across several methods, or when each branch brings its own dependencies.
