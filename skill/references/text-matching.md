# Text matching

First **normalize** both sides the same way: trim, collapse spaces, case-fold, and strip accents if "José" should equal "Jose". Equality on a stored, indexed normalized column solves many "fuzzy" requests with no distance function.

## Pick by problem

| Problem | Use | Watch out |
|---|---|---|
| Contains / autocomplete over a table | Postgres `pg_trgm` index with `ILIKE` | A B-tree, even on `lower(name)`, cannot serve `%term%`. Patterns with no extractable trigram (1–2 letters) scan the full index |
| Typo-tolerant search over a table | `pg_trgm` similarity (`%`, `<->`) | Default threshold is 0.3; tune on real data. `ORDER BY col <-> 'x' LIMIT n` is served by **GiST**, not GIN |
| Search by meaning of words, stems, ranking | Postgres full-text search | Does not handle typos; combine with trigrams |
| "Is it within k typos?" for one pair or a small list | Bounded Levenshtein | Set k by length (0 for ≤3 characters, 1 for ≤7, otherwise 2, as a starting point) |
| Swapped adjacent letters count as one typo | Damerau-Levenshtein / OSA | A little more state than Levenshtein |
| Short person names | Jaro-Winkler | Favors shared prefixes; not a metric, so no BK-tree |
| Words in another order ("Silva, José") | Sort/compare tokens, or trigrams | Edit distance scores these badly |
| Huge static dictionary, very high query rate | SymSpell | Precomputed deletes: fast lookups for a lot of memory and load time |

## Levenshtein: the classic form is rarely the right one

| Variant | Time | Memory | Use |
|---|---|---|---|
| Full matrix (textbook) | O(n·m) | O(n·m) | Only when the edit script itself is needed |
| One/two rows | O(n·m) | O(min(n,m)) | Exact distance with no limit |
| **Bounded, banded + early exit** | O(k·min(n,m)) | O(min(n,m)) | **Default**: "is it within k?" |
| Myers bit-parallel | O(n·⌈m/64⌉) | O(alphabet + ⌈m/64⌉) | Exact distance on a hot path; take a library |

Measured on random pairs (Apple M4, .NET 9; most pairs differ, so the bounded version exits early):

| Length | Full matrix | One row | Bounded, k=2 |
|---|---|---|---|
| 12 | 279 ns / 720 B | 213 ns / 0 B | 51 ns / 0 B |
| 200 | 115 µs / 162 KB | 90 µs / 0 B | 0.3 µs / 0.8 KB |

Saving memory barely changes CPU; the **limit** is what saves CPU.

**Before computing any distance, cut candidates**: length difference > k already rejects a pair; then group candidates and compare only inside a group. Comparing everyone with everyone is O(n²) pairs: 10k records are 50 million comparisons.

Know whether the grouping **loses matches**:

- **Exact**: cut each text into k+1 pieces. k edits cannot touch every piece, so a true match shares at least one piece intact, shifted by at most k. Index the pieces and verify the candidates with the bounded distance. Costs k+1 index entries per text.
- **Lossy**: first letter, city, birth date, a trigram similarity threshold. A typo in the grouped field hides the pair. Fine when missing some is acceptable; say so.

| All pairs within k=2, synthetic 4-word names | Every pair + bounded | Pieces |
|---|---|---|
| 3,000 | 0.14 s | 0.02 s |
| 60,000 | 50 s | 0.9 s |

Here every pair was enough for a few thousand texts; time your own data. Pieces lose their edge when texts are very short or k is large, because short pieces match almost everything. A BK-tree prunes poorly on names of similar length.

## Implementations

- **C#**: [EditDistance.cs](EditDistance.cs), ready to copy (bounded, fuzz-checked against the full matrix). It compares UTF-16 units, so normalize to NFC first. [SimilarPairs.cs](SimilarPairs.cs) finds all pairs within k using the pieces above (needs `EditDistance.cs`; fuzz-checked against every pair). [Fastenshtein](https://github.com/DanHarltey/Fastenshtein) (MIT) for one-against-many; its reusable instance is not thread-safe.
- **TS/JS**: [fastest-levenshtein](https://github.com/ka-weihe/fastest-levenshtein) (MIT): `distance`, `closest`.
- **Python**: [RapidFuzz](https://github.com/rapidfuzz/RapidFuzz) (MIT, C++ core).
- **Postgres**: [`levenshtein_less_equal`](https://www.postgresql.org/docs/current/fuzzystrmatch.html) when small distances matter; 255-character limit and no index support, so filter with [`pg_trgm`](https://www.postgresql.org/docs/current/pgtrgm.html) first. `unaccent()` is not immutable: index a stored normalized column.
- **Dictionary scale**: [SymSpell](https://github.com/wolfgarbe/SymSpell) (MIT).
- **Theory**: Myers, "A fast bit-vector algorithm for approximate string matching based on dynamic programming", JACM 1999, [doi:10.1145/316542.316550](https://doi.org/10.1145/316542.316550).

Similarity suggests; it does not decide. Merging people, payments or permissions needs an exact identifier or human confirmation.
