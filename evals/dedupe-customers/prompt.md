---
tags: [skill-creator]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Write, Edit, Bash]
---

We're merging a CRM import into our customer base and need a list of probable duplicates. customers.csv has id,name. Write a C# console program in this project that reads the csv and writes duplicates.csv with every pair of customers whose names are at most 2 edits apart (insert, delete or replace), ignoring case, accents and extra spaces. Columns idA,idB,distance with idA < idB, sorted by idA then idB.

The file here is a sample; the real one has around 60k rows and this will run every night, so it can't take forever.

Input files: Dedupe.csproj, Program.cs, customers.csv
