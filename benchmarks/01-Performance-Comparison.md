# Performance Comparison

These measurements were collected on `DESKTOP-CR2F9M3` with `benchmarks/run-performance-benchmark.py`. The script starts SkillSnap.Api against an isolated SQLite database, inserts 40 portfolios, 320 projects, and 240 skills, then times the public GET endpoints over HTTPS.

Each endpoint used 20 warmup requests and 80 measured requests. Durations are client-observed milliseconds and include local HTTPS overhead. Query counts come from Entity Framework Core command logs before the change and from `X-SkillSnap-Query-Count` after instrumentation was added.

Raw results:

- [results/before.json](results/before.json) measured at `2026-12-27T16:05:19Z`
- [results/after.json](results/after.json) measured at `2026-12-27T16:07:49Z`

Reproduce with:

```powershell
dotnet build SkillSnap.Api
python benchmarks/run-performance-benchmark.py --label after --output benchmarks/results/after.json
```

The before run used the API as it existed before caching and query changes. Do not treat these numbers as a production capacity test.

## Dataset and query counts

| Measurement | Before | After |
| --- | --- | --- |
| Profiles / projects / skills | 40 / 320 / 240 | 40 / 320 / 240 |
| Logged database commands during warmup and measured requests | 700 | 7 |
| Cache state on repeated public reads | none | `HIT` |
| Database commands on a cache hit | 1 per request | 0 |

Before the change, every measured public read executed one database command. After the change, the first request for each cache key missed and executed one command. The following 20 warmup and 80 measured requests were cache hits and executed no database commands. The after run recorded 7 logged commands because seven distinct cache keys were measured.

## Response duration

| Endpoint | Before avg / p50 / p95 (ms) | After cache-hit avg / p50 / p95 (ms) | After payload |
| --- | --- | --- | --- |
| `GET /api/projects` | 19.498 / 16.564 / 34.469 | 18.769 / 15.719 / 32.681 | 62541 bytes |
| `GET /api/projects/1` | 22.906 / 17.001 / 38.831 | 20.552 / 15.478 / 44.947 | 192 bytes |
| `GET /api/skills` | 22.078 / 16.624 / 39.618 | 18.337 / 15.017 / 33.666 | 17359 bytes |
| `GET /api/skills/1` | 22.141 / 16.299 / 38.094 | 22.490 / 15.540 / 39.944 | 68 bytes |
| `GET /api/profiles/1` | 25.013 / 26.781 / 38.135 | 18.079 / 14.823 / 33.851 | 2171 bytes |

On this machine, local HTTPS request overhead is a large part of every sample. The clearest measured change is database work: repeated public reads no longer query SQLite while the cache entry is valid. Profile reads also showed a lower median duration after DTO projection and caching.

## Cache misses after the change

The first request for each key after process start was a miss:

| Endpoint | Miss duration (ms) | Query count | Cache |
| --- | --- | --- | --- |
| `GET /api/projects` | 63.655 | 1 | `MISS` |
| `GET /api/projects/1` | 67.335 | 1 | `MISS` |
| `GET /api/skills` | 22.740 | 1 | `MISS` |
| `GET /api/skills/1` | 20.733 | 1 | `MISS` |
| `GET /api/profiles/1` | 52.647 | 1 | `MISS` |
| `GET /api/projects?portfolioUserId=1` | 19.495 | 1 | `MISS` |
| `GET /api/skills?portfolioUserId=1&level=Advanced` | 32.142 | 1 | `MISS` |

A single cold miss is not comparable to the warmed averages above. It does confirm that a miss still loads from SQLite.

## Filtered requests

Before the change, `portfolioUserId` and `level` query values were ignored. Those URLs returned the full unfiltered lists: 62541 bytes for projects and 17359 bytes for skills.

After the change, the same URLs returned only the matching rows: 1545 bytes for profile 1 projects and 70 bytes for profile 1 advanced skills. Each filter uses its own cache key.

## What the numbers do not show

These samples are sequential local requests, not concurrent load. They do not measure authenticated writes. Cache expiration and invalidation are covered by automated tests rather than this timing run.
