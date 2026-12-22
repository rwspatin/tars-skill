# Algorithms

Follows the path of ThePrimeagen's [The Last Algorithms Course You'll Need](https://master.dev/courses/algorithms/) ([notes](https://theprimeagen.github.io/fem-algos/), [exercises](https://github.com/ThePrimeagen/kata-machine)) and its [Part 2](https://master.dev/courses/advanced-algorithms/), turned into decisions for production code. Interviews ask you to implement these; at work you mostly **recognize** them and call the library or the database.

## Reading cost

- Big-O describes growth with the input, not speed. Name the input first: n of *what*?
- Loops over the input multiply when nested and add when sequential. Input halved each step is O(log n); halved with a full pass per level is O(n log n).
- Look for hidden loops: `Contains`, `IndexOf`, `RemoveAt(0)`, array spread, string concatenation, a query.
- Constants are dropped in theory and matter in practice: a simple O(n²) can win at small n. Assume the worst case unless the data guarantees otherwise.
- Count memory too. In garbage-collected languages allocation comes back as CPU and pauses, and copying a growing accumulator (`{...acc}`, `[...acc]`) in a loop turns O(n) into O(n²). For the same reason, an in-place algorithm run over an immutable array pays a full copy per swap: mutate a private copy and publish it once.
- "Amortized O(1)" hides spikes: a growing array or map occasionally stops to copy everything. Fine for throughput; presize when a single slow operation matters.

**Constraints buy speed.** A queue, stack or heap is fast because it refuses most operations. Pick the narrowest structure that covers the operations you need: list them (read by index, add at the end, remove from the front, find by key) before choosing.

## Recognize the problem

| The problem looks like | Technique | Cost | In production |
|---|---|---|---|
| Find in unordered data, once | Linear scan | O(n) | `First`, `find` |
| Find in **sorted** data, or the first value where a condition turns true | Binary search | O(log n) | `Array.BinarySearch` / `List.BinarySearch` with the sort's own comparer (a negative result encodes the insertion point); a database index; `git bisect` |
| Same, but each failure is expensive and only two are allowed | Jump by √n, then walk (the "two crystal balls") | O(√n) | Load or limit probing where a failed trial breaks something |
| Order items | Built-in sort | O(n log n) | For database rows, `ORDER BY`; add a matching index when `EXPLAIN (ANALYZE, BUFFERS)` and the workload justify it. `Array.Sort`/`List.Sort` are **unstable**; LINQ `OrderBy` and JS `sort` are stable. JS `sort()` without a comparer compares as text |
| FIFO, recent-N, bounded buffer | Ring buffer | O(1) at both ends | `Queue<T>` already is one; `Channel.CreateBounded` across threads. A JS array's `shift()` is O(n) in general |
| LIFO, undo, nested matching | Stack | O(1) | `Stack<T>`, array `push`/`pop` |
| Highest priority next, top k, merge sorted streams | Heap | O(log n) per change | `PriorityQueue` |
| Prefix, autocomplete | Trie | O(length) | Usually a database index; see [text-matching.md](text-matching.md) |
| Hierarchy or nested structure | Tree traversal | O(n) | Pre-order: copy or serialize. In-order: sorted output from a search tree. Post-order: delete or total the children first. To compare two trees, walk both in lockstep and check nulls too: value order alone can match for different shapes |
| Fewest steps, nearest first | BFS (queue) | O(V+E) | Unweighted edges only |
| Label or count connected regions (grid, graph) | Flood fill: DFS/BFS marking visited | O(V+E) | Enough when the data is fixed; union-find pays when connections keep arriving |
| Reachability, cycles, dependency order | DFS / topological sort | O(V+E) | Job order, module dependencies, permission inheritance |
| Cheapest path, **non-negative** weights | Dijkstra + heap | O((V+E) log V) | With negative weights use Bellman-Ford, which also detects negative cycles (no cheapest path exists then) |
| Connect everything at least cost; "same group?" | Kruskal / Prim; union-find | O(E log E); near O(1) per operation | Clustering duplicates: union-find over the matched pairs |
| Same subproblem solved repeatedly | Memoization / dynamic programming | states × work per state | Memoize first; go bottom-up to avoid deep recursion, or when only the last few states need keeping |
| Best contiguous run | Running best (Kadane) | O(n) | Replaces nested loops |
| Assign limited capacity through a network | Max-flow / min-cut | Depends on the algorithm | Use a solver library |

## Recursion

- Write the base cases first, before the recursive step. A grid or graph has four: out of bounds, blocked, already visited, found.
- Each call has three moments: before (pre), the recursion, after (post). Undoing state in *post* is backtracking.
- Use it when the data branches (tree, graph, nested JSON). For a linear walk, use a loop.
- Depth is a resource. When users control the depth, or it can reach thousands, cap it or use an explicit stack: in .NET a stack overflow kills the process and cannot be caught.
- Every call also costs a stack frame. On a hot path shown by a profiler, a loop with an explicit stack may be faster; elsewhere keep the clearer version.
- On anything that may contain a cycle, keep a visited set. "Parent" columns can form cycles through bad data; Postgres recursive CTEs offer a [`CYCLE` clause](https://www.postgresql.org/docs/current/queries-with.html).

## Trees and graphs

- **Tree shape decides speed**: a search tree is O(log n) only while balanced; sorted inserts turn a naive one into a list. Use `SortedDictionary`/`SortedSet` (red-black trees) rather than writing one.
- **B-trees are why database indexes work**: wide nodes mean few page reads, and keys stay ordered, so one index serves equality, ranges and `ORDER BY`. A composite index is most useful from its leftmost columns; every index adds maintenance to writes.
- **Represent a graph** with an adjacency list (O(V+E) memory). A matrix is O(V²) and pays only for small or dense graphs with constant "is there an edge?" checks.
- Dijkstra with .NET's `PriorityQueue`: there is no cheap decrease-key, so enqueue the improved distance again and skip stale entries on dequeue.
- In SQL, prefer one recursive CTE over one query per level.

## Hash maps

- Expected O(1), worst case O(n) when keys collide. Growing is an O(n) resize, so presize when n is known and the platform allows it.
- A key's hash must not change while it is in the map: use immutable keys. In C#, override `Equals` and `GetHashCode` together, or use a `record` with immutable members. JS `Map` compares object keys by identity; to look up by value, use a stable ID or an unambiguous encoding of the fields.

## LRU cache

Combines two structures: a hash map finds the entry in O(1), a doubly linked list keeps recency in O(1). Reading also writes (it moves the entry), so sharing it across threads needs a lock.

- **C#**: `IMemoryCache` with expiry covers most cases. For a size limit, create a dedicated `MemoryCache` and set `Size` on every entry; a `SizeLimit` on the shared DI cache breaks code that adds entries without one. For exact LRU, `Dictionary<TKey, LinkedListNode<…>>` + `LinkedList`, keeping the key in the node so eviction can remove it from the map.
- **TS**: `Map` iterates in insertion order, so it is enough by itself:

```ts
class Lru<K, V> {
  private readonly items = new Map<K, V>();
  constructor(private readonly capacity: number) {
    if (!Number.isInteger(capacity) || capacity < 1) throw new RangeError("capacity must be a positive integer");
  }

  get(key: K): V | undefined {
    if (!this.items.has(key)) return undefined;
    const value = this.items.get(key) as V;
    this.items.delete(key);
    this.items.set(key, value);
    return value;
  }

  set(key: K, value: V): void {
    this.items.delete(key);
    this.items.set(key, value);
    if (this.items.size > this.capacity) this.items.delete(this.items.keys().next().value as K);
  }
}
```

## Before writing an algorithm by hand

1. Draw one small example with boxes and arrows, or a table of states, then code it.
2. Check whether the language, the database or an installed library has it. Hand-written sorts, hash maps and balanced trees belong in exercises. If you must partition by hand (quickselect), pick a random pivot: first or last is O(n²) on sorted input, and always-the-middle only avoids the obvious cases.
3. If you still write it, test: empty, one item, duplicates, already sorted, reversed, not found, first and last position. Compare against a naive version on random input.

Going deeper: *Introduction to Algorithms* (CLRS) and *A Common-Sense Guide to Data Structures and Algorithms* (Wengrow), both recommended in the course; [Use The Index, Luke](https://use-the-index-luke.com/) for database indexes.
