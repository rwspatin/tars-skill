# tars

A [Claude Code](https://claude.com/claude-code) skill that gives an AI agent engineering judgment about architecture, design patterns, data structures, algorithms and over-engineering. Every choice above plain code has to say what it buys, what it costs (CPU, memory, complexity) and what the simpler alternative was.

## What it does

- **Climbs a ladder before writing code**: does it need to exist → already in the codebase → stdlib/platform/database → installed dependency → one line → minimal new code.
- **Picks patterns by pressure**: 12 useful patterns, each with a lighter form to try first, plus the ones your language already solves.
- **Picks data structures at the real n**, not only by Big-O.
- **Knows the optimized variants**: for example, bounded Levenshtein instead of the textbook matrix (0.3 µs vs 115 µs on 200-character strings that differ), and when a Postgres trigram index beats both.
- **Flags over- and under-engineering** in reviews, each with the simpler replacement.

## Opinions

| Topic | Default |
|---|---|
| Application flow | One use case class per operation with business rules, called directly; plain CRUD may stay in the endpoint; no mediator |
| Reflection | None in production code you write |
| Regex | Last resort; static and source-generated when used |
| Reuse | Share code when the rule is the same, not when it merely looks alike |

Disagree with one? Say so in your project's `CLAUDE.md` ("we use MediatR for application flow"); the skill puts project instructions first.

The principles apply to any language. The concrete recipes are deepest for C#/.NET and PostgreSQL, with notes for TypeScript.

## Install

As a plugin:

```sh
claude plugin marketplace add rwspatin/tars-skill
claude plugin install tars@rwspatin-tars
```

Or as a symlink:

```sh
git clone https://github.com/rwspatin/tars-skill.git
ln -s "$(pwd)/tars-skill/skill" ~/.claude/skills/tars
```

Claude loads it on its own when the task involves these choices. You can also ask: "use the tars skill to review this module for over-engineering".

## Contents

| File | About |
|---|---|
| [SKILL.md](skill/SKILL.md) | Steps, trade-off gate, house rules, smells |
| [architecture.md](skill/references/architecture.md) | Dependency rule, use cases, SOLID as questions |
| [patterns.md](skill/references/patterns.md) | Design patterns |
| [algorithms.md](skill/references/algorithms.md) | Recognizing the problem: search, sort, recursion, trees, graphs, hash maps, LRU |
| [data-structures.md](skill/references/data-structures.md) | Collections, caches, queues |
| [text-matching.md](skill/references/text-matching.md) | Fuzzy search and edit distance |
| [dotnet.md](skill/references/dotnet.md) | Use cases, reflection alternatives, regex |
| [EditDistance.cs](skill/references/EditDistance.cs) | Bounded Levenshtein, ready to copy |
| [SimilarPairs.cs](skill/references/SimilarPairs.cs) | All near-duplicate pairs, comparing only likely candidates |

## Reproduce the numbers

Needs the .NET 9 SDK. It first fuzz-checks `EditDistance.cs` and `SimilarPairs.cs` against the textbook algorithm and brute force, then runs the benchmarks.

```sh
dotnet run -c Release --project bench
```

## Evals

`evals/` holds five tasks in the layout `claude plugin eval` reads; each run is billed to your account.

```sh
claude plugin eval . --allow-tools Write,Edit,Bash --scaffold
```

The graders also look for qualities the prompts leave unsaid, such as surviving a hostile line or explaining a trade-off. `check.sh` runs the code the agent wrote, so run it in the agent's sandbox.

| Case | Checks |
|---|---|
| `add-carrier` | A pattern is worth adding here: the same `switch` in four methods and more variants coming. `check.sh` compares every command with the expected output |
| `access-log-report` | Exact results, speed and memory on a large hostile log. `make-log.py` writes a log and its answer |
| `dedupe-customers` | Exact near-duplicates, still fast at 60k rows |
| `review-product-service` | A review that finds the real problems and defends what should stay |
| `cancel-order-flow` | Refund rules, including two cancels at the same time. The rest checks the opinions above (direct use case, no mediator, nothing speculative), so a different but working design can score lower |

## Credits

- The ladder is inspired by [Ponytail](https://github.com/DietrichGebert/ponytail) (MIT).
- Pattern reference: [Refactoring.Guru](https://refactoring.guru/design-patterns/catalog). The skill links to it and does not copy its content.
- Architecture and SOLID: [Robert C. Martin's blog](https://blog.cleancoder.com/) (Uncle Bob). *Clean Code*'s style rules are intentionally left out.
- Algorithms path: [The Last Algorithms Course You'll Need](https://master.dev/courses/algorithms/) and [Part 2](https://master.dev/courses/advanced-algorithms/) by ThePrimeagen (the first is free with an account; Part 2 needs a membership). The text here is original; the [course notes](https://theprimeagen.github.io/fem-algos/) are CC-BY-NC-4.0. This project is not affiliated with any of the authors cited.
- The name is a nod to the plain, honest robot in *Interstellar*. This is an unofficial, non-commercial project, not affiliated with or endorsed by the film's rights holders, and it uses no material from the film.

## License

[MIT](LICENSE)
