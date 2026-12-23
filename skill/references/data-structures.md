# Data structures

Order of attack: **fewer round trips → less data → better structure → micro-optimization.** One query per loop item costs more than any collection choice; filter, sort, join, page and aggregate in the database, with an index that fits the query.

## Choosing

| Need | Default | Move to | Cost of moving |
|---|---|---|---|
| Ordered items, iteration | `List<T>` / array | — | Insert/remove in the middle is O(n), yet usually beats a linked list thanks to cache locality. A linked list is O(1) only when you already hold the node; removing by value or index still scans |
| Repeated lookup by key | `Dictionary` / `Map` | `FrozenDictionary` (.NET 8+) for a set built once and read for the process lifetime | More memory than a list; frozen is expensive to build |
| Membership, dedupe | `HashSet` / `Set` | Plain list for a handful of items | Hash + buckets per set |
| Many values per key, in memory | `ToLookup` / `Dictionary<K, List<V>>` | — | O(n) build; replaces a nested O(n·m) loop |
| Always sorted while changing | Sort once at the end | `SortedDictionary` / `SortedSet` | O(log n) per operation, one node allocation per item |
| Next by priority | Sort, if the set is fixed | `PriorityQueue` | O(log n) enqueue/dequeue; equal priorities are **not** FIFO, so add a sequence number to the priority |
| Top k of n | `OrderBy().Take(k)` | `PriorityQueue` of size k for a stream | O(k) memory, O(n log k) time |
| Producer/consumer in process | `Channel.CreateBounded` | Durable queue when work must survive a restart | Bounded = producers wait or drop; unbounded = memory grows |
| Cache | None | `IMemoryCache` with expiry, or a dedicated size-limited `MemoryCache` (see [algorithms.md](algorithms.md#lru-cache)); distributed when instances should share entries | Stale data, invalidation, memory. Sharing is not consistency: correctness stays in the database |
| Prefix search, or keys that are paths (`videos/{id}/title`) read or invalidated by subtree | Database index / sorted array + binary search | Trie | Many small nodes; high memory. Deleting either prunes empty nodes (more work) or leaves them (more memory) |
| "Definitely not seen" at huge n | `HashSet` | Bloom filter | About 10 bits per item at 1% false positives; standard form cannot delete |
| Approximate distinct count | `COUNT(DISTINCT)` | HyperLogLog (Redis: up to 12 KB, 0.81% standard error) | Approximate, and items cannot be listed |
| Hierarchy in SQL | Parent id + recursive CTE | Closure table / `ltree` when subtree reads dominate | Extra writes when moving nodes |

## Measured reference points

Apple M4, .NET 9, short string keys. Use the shape, not the digits; measure on your own data.

- `List.Contains` vs `HashSet.Contains`: 8 vs 12 ns at n=4, 11 vs 16 at 8, 16 vs 13 at 16, 47 vs 16 at 64. These are lookups only: building the set is itself O(n), so it pays with repeated lookups over more than about a dozen items, and a single lookup should just scan.
- Building 1,000 entries: `Dictionary` 11 µs / 31 KB, `FrozenDictionary` 52 µs / 130 KB. Keep a frozen collection in a long-lived field; inside a request use `Dictionary` unless a measurement says otherwise. Trusted keys only.

## Checks

- `Contains`, `Find`, `First` or `await` on I/O inside a loop: is this O(n·m), or N+1 queries?
- What limits the number of keys? Anything a client can choose (path, user agent, search term, IP) grows without limit on a public system, even when real usage has few values. Only a cap on entries or bytes bounds it, and a cap drops data, so make the program say when it was reached. Expiry helps with normal traffic, not with a flood inside one window. Without a cap, state plainly that memory grows with it.
- Presize (`new List<T>(count)`) when the count is known.
- Slices may share memory: Node's `Buffer.subarray`, typed-array `subarray` and .NET `Span`/`Memory` are views, so writing to one changes the other and a small view keeps the whole buffer alive. `Array.prototype.slice` copies (shallow).
- Large results: page or stream them.
- `ArrayPool`, `Span`, `stackalloc`, structs: hot paths shown by a profiler. Pooling cuts GC work but adds stale-data and use-after-return bugs: clear on return anything sensitive. `stackalloc` only with a small fixed bound, outside loops.
- Parallelism helps CPU-bound work; for I/O use bounded concurrency. `DbContext` is not thread-safe.

References: [selecting a collection](https://learn.microsoft.com/en-us/dotnet/standard/collections/selecting-a-collection-class) · [FrozenDictionary](https://learn.microsoft.com/en-us/dotnet/api/system.collections.frozen.frozendictionary-2) · [PriorityQueue](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.priorityqueue-2) · [Big-O cheat sheet](https://www.bigocheatsheet.com) · [Redis HyperLogLog](https://redis.io/docs/latest/develop/data-types/probabilistic/hyperloglogs/)
