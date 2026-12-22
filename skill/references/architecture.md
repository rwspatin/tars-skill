# Architecture and SOLID

From Robert C. Martin (Uncle Bob): the Clean Architecture dependency rule, use cases and SOLID, applied under this skill's trade-off gate. Function length, naming and comment style are out of scope here: follow the project's own conventions.

## The dependency rule

[Source code dependencies point inward](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html): business rules know nothing about the web framework, the ORM's types or a vendor's SDK.

- **Domain**: entities and rules that hold regardless of the application.
- **Use cases**: application rules; they orchestrate entities and call what they need through interfaces they own.
- **Edges**: HTTP, database, queues, vendors. They depend on the inside and translate at the border.

What crosses a boundary is a simple request or response type, shaped for the inside. Entities and database rows stay behind it.

The number of layers is not part of the rule; Martin calls the circles schematic. Start with the fewest that keep the rule true:

| Situation | Structure |
|---|---|
| CRUD without business rules, script, small service | Endpoint + `DbContext`/query, validation at the edge; add a use case once business rules or coordination need one |
| Real business rules, several entry points | Endpoint → use case → domain, infrastructure at the edge, behind an interface where the inside needs a boundary |
| Several teams or modules changing independently | The same, split by business module first, then by layer |

**Costs**: mapping between types, more files per feature, a jump between projects for each change. **Buys**: rules testable without a database or HTTP, and vendor changes contained at the edge. Without business rules or another concrete boundary to protect, the extra layers usually cost more than they buy.

A database is a detail for the *business rules*, not for performance: queries, indexes, transactions and constraints deserve deliberate design, inside the infrastructure code.

**Defer what you can**: keep choices such as vendor, broker or cache [open until there is information to decide](https://blog.cleancoder.com/uncle-bob/2016/01/04/ALittleArchitecture.html). Deferring means not building it yet, rather than building an abstraction for every option.

## SOLID as questions

Restated from Martin's [2020 summary](https://blog.cleancoder.com/uncle-bob/2020/10/18/Solid-Relevance.html). Use each to diagnose a pain you can point at.

| Principle | Ask | Act when | Overdone when |
|---|---|---|---|
| **Single responsibility** | [Who asks for this to change?](https://blog.cleancoder.com/uncle-bob/2014/05/08/SingleReponsibilityPrinciple.html) Different people or business functions belong in different modules | A change for finance breaks the report for HR | One class per method; "does one thing" read literally |
| **Open/closed** | Does each new variant force edits in several existing places? | The variants are real and keep arriving | Extension points for variants nobody asked for |
| **Liskov substitution** | Can a caller use any implementation without knowing which? | An implementation throws `NotSupported`, or callers check the type | — |
| **Interface segregation** | Does this consumer depend on members it never uses? | Fakes and implementations fill in methods they do not need | One interface per method by default |
| **Dependency inversion** | Does a business rule depend on an I/O or vendor detail? | At a boundary: database, network, clock, vendor | An interface for every class |

The inside owns the interface: `IPaymentGateway` lives beside the use case and speaks the domain's language; the adapter for the vendor lives at the edge.

## Reuse and responsibility together

Shared code between two use cases is right when the same person would ask for both to change. If finance and HR both "calculate hours" by different policies, two similar functions are correct.

## Limits

- Dependency inversion at a true boundary justifies an interface with one implementation. Inside a layer it does not.
- If the repo already has a layering, follow it, even when a leaner one would do.
- Splitting has a cost too: [Martin and John Ousterhout debated it](https://github.com/johnousterhout/aposd-vs-clean-code) and agree code can be over-decomposed. If understanding one piece requires reading the others, join them.
