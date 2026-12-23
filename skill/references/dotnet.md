# .NET

## Use case

```csharp
public sealed class RenameTagUseCase(ITagRepository tags)
{
    public async Task<Result<TagResponse>> Handle(
        Guid id, RenameTagRequest request, CancellationToken cancellationToken)
    {
        // validate → load → apply the rule → persist → map
    }
}

services.AddScoped<RenameTagUseCase>();
```

- Inject the concrete class into the endpoint. Add an interface when a second implementation or a test at that boundary needs it.
- Match the repo's method name and result type.
- One public operation per class. Shared rules move to the domain entity or a domain service; a use case does not call another use case.
- **Check-then-act is a race.** `if (coupon.Uses < coupon.Max) { apply; coupon.Uses++; }` goes over the limit when two requests arrive together: both read the old count before either saves. When the action calls an outside provider, the damage cannot be rolled back. Claim the change first and atomically (`UPDATE … WHERE id = @id AND uses < max` and continue only if one row changed, a concurrency token, or a lock for in-memory state), then act. That stops different requests from passing the limit; for the *same* request sent twice, store an idempotency key with the claim, under a unique constraint, and pass that key to the provider. Decide what happens when the action fails after the claim: an in-between state that can be retried is safer than guessing.
- Cross-cutting work goes to what the platform has: middleware and endpoint filters for HTTP, EF interceptors for auditing, an explicit call for the rest.

**Why no mediator.** `Send(request)` hides which handler runs, breaks "go to definition", and turns a missing handler into a runtime error. MediatR caches its reflection per request type, so the CPU cost is small after the first call; the lasting costs are indirection, assembly scanning, weaker trimming/AOT support and a license key in current versions. In a repo that already uses it, leave existing handlers alone unless asked to migrate; new operations are use case classes, unless the project's instructions mandate the mediator.

## Instead of reflection

| Temptation | Use |
|---|---|
| Assembly scanning for DI | Explicit registrations in one extension method per module |
| Object mapping by name | A constructor, `ToResponse()` method, or Mapperly (source-generated) |
| `Activator.CreateInstance(type)` | `Func<T>` factory, keyed services, `switch` |
| Looking up a property by name (dynamic sorting) | A `switch` or dictionary from allowed names to typed expressions; this is also the safe allowlist |
| Reading attributes at runtime | An interface member, or a source generator |
| Enum text via attributes | `switch` expression |
| JSON on hot paths or AOT | [`JsonSerializerContext`](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/source-generation) |
| Calling a private method in a test | Test through the public behavior |

`typeof(X)`, `nameof` and generics are fine. So are frameworks that reflect internally (EF Core, ASP.NET, xUnit). Tests that assert conventions, such as "every admin endpoint has `[Authorize]`", may reflect.

## Regex

Try first: `Contains`, `StartsWith`, `Split`, `IndexOfAny` (with `SearchValues` on .NET 8+), `char.IsAsciiDigit`, `int.TryParse`, `Guid.TryParse`, `Uri.TryCreate`, `MailAddress.TryCreate`, a short loop. HTML, JSON, CSV and URLs get a parser; HTML shown to users gets a sanitizer.

When a regex is clearer:

```csharp
public static partial class SlugRules
{
    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.None, matchTimeoutMilliseconds: 200)]
    private static partial Regex SlugRegex();

    public static bool IsSlug(string value) => value.Length <= 200 && SlugRegex().IsMatch(value);
}
```

- `[GeneratedRegex]` (.NET 7+) replaces `static readonly` + `RegexOptions.Compiled`: it caches a singleton, has no startup compile and **ignores** `Compiled`. Partial properties work from C# 13 / .NET 9.
- Before .NET 7, or for a pattern known only at startup: `private static readonly Regex X = new(pattern, RegexOptions.Compiled, timeout)`.
- Untrusted input: cap the length first, set a timeout, avoid nested quantifiers such as `(a+)+`. `RegexOptions.NonBacktracking` guarantees linear time in the input, but falls back to a normal cached `Regex` under the generator and has no lookarounds or backreferences.
- Patterns stay constant; user text inside one goes through `Regex.Escape`.
- `$` also matches before a final `\n`; validate with `\z`.
- Add `RegexOptions.CultureInvariant` with `IgnoreCase` for technical text.

Measured on a 28-character slug check (Apple M4, .NET 9): `new Regex(…, Compiled)` per call 355 µs; `new Regex` per call 0.85 µs; `Regex.IsMatch` static 89 ns; static `Compiled` and generated both 38 ns; hand-written loop 14 ns. Generated matches `Compiled` on throughput and wins on startup and AOT. Creating a regex per call is the expensive mistake, and `Compiled` makes it ~400× worse.

References: [source generators](https://learn.microsoft.com/en-us/dotnet/standard/base-types/regular-expression-source-generators) · [best practices](https://learn.microsoft.com/en-us/dotnet/standard/base-types/best-practices-regex)

**TypeScript**: a regex literal in a module-level `const`. Omit the `g` flag when using `.test()`, since it keeps `lastIndex` between calls. There is no built-in timeout, so the length cap matters more.
