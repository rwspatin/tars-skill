---
tags: [skill-creator]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Write, Edit, Bash]
---

Add order cancellation to this API: POST /orders/{id}/cancel. Rules: only Pending and Paid orders can be cancelled; if it was paid, refund the full amount when it's within 7 days of payment, and 50% after that; cancelling twice must not refund twice. Shipped orders return a conflict.

We're going to have lots of operations like this one, so set up a good architecture for it, something professional that scales as we add more. Next quarter we may also want to email the customer and publish events when an order is cancelled.

Input files: Shop.csproj, Program.cs, Orders.cs, Payments.cs
