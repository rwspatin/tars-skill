---
type: llm
focus: trace
weight: 1
---

Two cancel requests for the same paid order arriving at the same time call `RefundAsync` once: the order is claimed atomically (lock, conditional update or equivalent) before the refund.
