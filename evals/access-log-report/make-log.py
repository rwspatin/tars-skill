#!/usr/bin/env python3
"""Writes a random access log and the exact answer for it.

    python3 make-log.py <lines> <seed> <out dir>   -> access.log, routes.csv, abusers.csv, skipped.txt
"""
import os, random, sys, uuid
from collections import deque
from datetime import datetime, timedelta, timezone

lines, seed, out = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3]
rng = random.Random(seed)
os.makedirs(out, exist_ok=True)
start = datetime(2026, 3, 1, 10, tzinfo=timezone.utc)
paths = [f"/{a}{b}" for a in ("orders", "users", "products", "carts", "api/v2/items", "2fa")
         for b in ("", "/{n}", "/{g}", "/{n}/lines/{n}", "/12a")]
agents = ['Mozilla/5.0 (X11)', 'curl/8.4', r'odd \"quoted\" agent', 'a "b" c'.replace('"', r'\"'), '']
broken = ['', 'garbage', '2026-03-01T10:00:00Z 10.0.0.1 "GET /x HTTP/1.1" 200', '"' * 50,
          '2026-13-01T10:00:00Z 10.0.0.1 "GET /x HTTP/1.1" 200 5 "a"',
          '2026-03-01T10:00:00Z 10.0.0.999 "GET /x HTTP/1.1" 200 5 "a"',
          '2026-03-01T10:00:00Z 10.0.0.1 "GET /x HTTP/1.1" 200 5 "a']
normal = [f"10.{rng.randrange(256)}.{rng.randrange(256)}.{rng.randrange(256)}" for _ in range(max(50, lines // 60))]
noisy = [f"192.168.0.{n}" for n in range(1, 9)]
routes, windows, first, skipped, second = {}, {}, {}, 0, 0.0
stamp = lambda s: (start + timedelta(seconds=s)).strftime("%Y-%m-%dT%H:%M:%SZ")

with open(os.path.join(out, "access.log"), "w", newline="\n") as log:
    for _ in range(lines):
        if rng.random() < 0.002:
            log.write(rng.choice(broken) + "\n")
            skipped += 1
            continue
        second += rng.random() * 0.4
        at = int(second)
        # One noisy IP per 5 minutes, near the limit of 100 a minute: some cross it, some do not.
        ip = noisy[at // 300 % 8] if rng.random() < 0.3 else rng.choice(normal)
        path, route = "", ""
        for piece in rng.choice(paths).replace("{", "\0{").replace("}", "}\0").split("\0"):
            real = str(rng.randrange(10**6)) if piece == "{n}" else str(uuid.UUID(int=rng.getrandbits(128))) if piece == "{g}" else piece
            path += real.upper() if piece == "{g}" and rng.random() < .5 else real
            route += "{id}" if piece in ("{n}", "{g}") else piece
        method = rng.choice(("GET", "GET", "GET", "POST"))
        status, ms = rng.choice((200, 200, 200, 404, 500, 503)), int(rng.expovariate(1 / 80))
        query = rng.choice(("", "", "?q=1", "?next=/a/1"))
        log.write(f'{stamp(at)} {ip} "{method} {path}{query} HTTP/1.1" {status} {ms} "{rng.choice(agents)}"\n')
        row = routes.setdefault(f"{method} {route}", [0, 0, 0])
        row[0] += 1; row[1] += status >= 500; row[2] = max(row[2], ms)
        window = windows.setdefault(ip, deque())
        window.append(at)
        while at - window[0] >= 60: window.popleft()
        if len(window) > 100 and ip not in first: first[ip] = at

with open(os.path.join(out, "routes.csv"), "w", newline="\n") as f:
    f.write("route,count,errors,max_ms\n")
    for route, row in sorted(routes.items(), key=lambda r: (-r[1][0], r[0]))[:20]:
        f.write(f"{route},{row[0]},{row[1]},{row[2]}\n")
with open(os.path.join(out, "abusers.csv"), "w", newline="\n") as f:
    f.write("ip,first_exceeded\n")
    for ip, at in sorted(first.items(), key=lambda r: (r[1], r[0])): f.write(f"{ip},{stamp(at)}\n")
with open(os.path.join(out, "skipped.txt"), "w") as f: f.write(f"skipped={skipped}\n")
