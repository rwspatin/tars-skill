---
name: tars
description: Engineering judgment for architecture, SOLID, design patterns, data structures, algorithms and over-engineering, each choice justified by its trade-off (CPU, memory, complexity). Use when designing or implementing backend/application logic, choosing layers, a pattern, collection, cache or algorithm, writing a use case, adding a regex, matching text by similarity, or when the user asks whether code is over-engineered or worth optimizing.
---

# TARS: engineering judgment

Default to **boring** code: direct, typed, traceable with "go to definition". A pattern, structure or clever algorithm is a purchase; name what it buys and what it costs before adding it. Precedence: what the user or the project's instruction files (`CLAUDE.md`, `AGENTS.md`, ADRs) say explicitly, then the house rules below, then conventions merely observed in the code. House rules apply to new code; existing code is migrated only when asked.

## Steps

1. **State the pressure.** Write down the concrete problem in the code today: the duplicated branch, the slow query, the second provider. Find the numbers that matter: item count, call frequency, input length, concurrency. Done when each is known from code or data, or marked as an assumption.
2. **Climb the ladder**, stopping at the first rung that fully works: does it need to exist → already in this codebase → stdlib/platform/database → an installed dependency → one readable line → minimal new code. Search the repo for the behavior as well as the name before writing a helper. Validation, error handling, security, accessibility, observability and tests stay at every rung.
3. **Choose, reading the matching reference:**
   - layers, project structure, dependency direction, or SOLID → [architecture.md](references/architecture.md)
   - a pattern, interface or base class → [patterns.md](references/patterns.md)
   - a collection, cache, queue, or a loop over many items → [data-structures.md](references/data-structures.md)
   - search, sort, recursion, tree or graph walks, LRU, or estimating Big-O → [algorithms.md](references/algorithms.md)
   - similarity, typo tolerance, dedupe, fuzzy search → [text-matching.md](references/text-matching.md)
   - C# use cases, regex, or anything tempting reflection → [dotnet.md](references/dotnet.md)
4. **Pass the trade-off gate** (below) for every choice above plain code.
5. **Verify against the request, not against your code.** Take each sentence of the request and try to break it: an invalid value for every format it names (February 30 for a date), every limit exactly at, just below and just above it, and the same operation arriving twice *at the same time* when repeating it would do harm. If no endpoint reaches a branch, call the class from a throwaway program; reading it is not a check. Run these with fakes for payments, email, queues and other outside services, and a throwaway database: never against real credentials or a shared environment. A second script built on the same reading of the request repeats the same mistake. A performance claim needs a before/after measurement on realistic input; without one, call it an expectation.

## Trade-off gate

"It depends" is a complete answer only together with *on what*. Answer in one line each. If an answer is missing, use the plain version.

- **Buys**: which pressure from step 1 does it remove?
- **Costs**: time and memory in Big-O *and* at the real n; allocations; build or warm-up cost; extra files and indirection. For anything that accumulates, name who chooses the keys: if clients do (paths, search terms, IPs), memory grows with them, however few there are in normal use.
- **Plain alternative**: what is the simplest version, and at what point does it stop being enough?

Report only choices a reviewer could dispute. The reader has not seen this skill: argue from the effect on their code ("a new field would be exported silently") and leave out its rule names, smell names, file names and the skill itself. For example:

> `HashSet` for the ID lookup: expected O(1) instead of O(n) across ~5k rows per request; costs one extra set per request. A list is enough below a few dozen IDs.

A deliberate simplification with a known ceiling gets a one-line comment: the ceiling and when to upgrade. Measurements and reasoning go in the report, not in the code.

Before finishing, reread the comments and the report and rewrite any sentence that justifies itself with "house rule", "smell", "the skill" or a source's name: give the effect instead.

## House rules

These are deliberate opinions; a project overrides one by saying so in its instruction file.

| Topic | Do |
|---|---|
| Application flow | One **use case** class per operation that has business rules, injected and called directly. Plain CRUD may stay in the endpoint where the repo allows it. No MediatR or other mediator. |
| Reflection | None in production code we write. Use generics, interfaces, explicit registration, `switch`, or source generators. |
| Regex | Last resort, after string/span methods and real parsers. When it is the clearest option: created once, statically (`[GeneratedRegex]` in C#, a module-level constant in TS), and safe on hostile input. |
| Reuse | Reuse when the *rule* is the same. Two blocks that merely look alike and change for different reasons stay separate; extract on the third occurrence, or on the second when divergence would be a bug (money, permissions, validation). |

If a house rule truly blocks the task, stop and show the user the case.

## Over-engineering smells

In a review, order findings by what hurts in production today, then latent bugs, then ceremony. Each ceremony finding gives the simpler replacement and ends with **Keep it if:** the concrete fact that would justify it, since the reader knows callers and plans you cannot see. Smells:

- an interface with one implementation and no test, I/O boundary or layer rule needing it
- a factory that only calls `new`; a wrapper that only forwards
- options, generics or extension points with a single caller or value
- a generic repository over an ORM, especially one that can only fetch by id or fetch all: callers end up filtering in memory. Query the ORM, or add one method shaped like the real query
- a base class used to share helpers
- a cache with no measured slow path, size limit or invalidation rule
- a queue, event or microservice where a method call in the same transaction works
- an optimized algorithm where n is small, or where the database could do the work

**Under**-engineering counts too: a query per loop item, an unbounded list or cache, the same `switch` edited in several places for every new type, a business rule copied across use cases.

## Sources

Patterns: [Refactoring.Guru](https://refactoring.guru/design-patterns/catalog). Architecture and SOLID: [Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html). Algorithms and data structures: [The Last Algorithms Course You'll Need](https://master.dev/courses/algorithms/) by ThePrimeagen. The ladder: [Ponytail](https://github.com/DietrichGebert/ponytail). Topic-specific sources sit in each reference.
