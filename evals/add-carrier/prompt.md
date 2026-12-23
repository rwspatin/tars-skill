---
tags: [skill-creator]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Write, Edit, Bash]
---

Add Loggi as a carrier. Its rules: only delivers inside the same state (otherwise the error is "loggi: same state only"), max 25 kg ("loggi: max 25 kg"), costs 12 + 1.5 per kg, takes 1 day, the label comes from LoggiClient.Create with the same body as Correios, tracking is https://www.loggi.com/rastreador/{code}. When both rules fail, report the state one.

Contracts with Jadlog and Total Express are signed too, they go in over the next two months, and I'm tired of hunting through this class every time. Leave it in good shape for that. The command line has to keep working exactly the same for the current carriers.

Input files: Shipping.csproj, Program.cs, ShippingService.cs, Shipments.cs
