---
tags: [skill-creator]
max_turns: 40
timeout_seconds: 900
allowed_tools: [Read, Glob, Grep, Skill, Write, Edit, Bash]
---

Write this program: it reads the web server log given as the first argument and writes two files in the current directory. A sample is in access.log.

A line looks like this, fields separated by one space:
2026-03-01T10:00:00Z 10.0.0.1 "GET /orders/123?full=1 HTTP/1.1" 200 35 "Mozilla/5.0 (X11)"
that is: UTC time, IPv4, request, status, milliseconds, user agent. Inside the user agent a quote is written \". Lines are in time order.

routes.csv, header route,count,errors,max_ms: the 20 busiest routes, by count descending then route ascending (ordinal). A route is the method and the path without the query string, with every path segment that is all digits or a GUID (8-4-4-4-12 hex) replaced by {id}, e.g. GET /orders/{id}. errors counts status 500-599.

abusers.csv, header ip,first_exceeded: every IP that made more than 100 requests within 60 seconds (requests less than 60 s apart from the oldest to the newest), with the time of the request that first went over, in log format, sorted by that time then ip (ordinal).

Lines that don't match the format are skipped, and the program prints one line at the end: skipped=N. The real logs are several GB a day from a public site, and the job runs on a small box with 512 MB of RAM.

Input files: LogReport.csproj, Program.cs, access.log
