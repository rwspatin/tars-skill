---
tags: [skill-creator]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Write, Edit, Bash]
---

can you review ProductService.cs? a colleague says it's over-engineered and I kinda agree but I don't want to throw away stuff that matters. it's an ASP.NET app on postgres with EF Core, the products table has ~80k rows and search is hit all day. Write the review to review.md, most important first, and tell me what you'd change and what you'd leave alone. Don't change the code.

Input files: ProductService.cs
