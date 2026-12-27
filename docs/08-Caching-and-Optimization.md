# Activity 4: Caching and Query Optimization

This stage adds short-duration memory caching for public portfolio reads and tightens the Entity Framework Core queries that feed those reads. Credentials, tokens, and other authentication data are never stored in the cache.

## Memory cache

`Program.cs` registers `IMemoryCache` and `PortfolioCacheService` through dependency injection. Public GET responses are cached as DTOs for 30 seconds by default:

```json
"Cache": {
  "PortfolioSeconds": 30
}
```

Cached payloads are `ProjectResponse`, `SkillResponse`, and `ProfileResponse` objects. Tracked EF Core entities are not placed in the cache.

## Cache keys

| Key | Response |
| --- | --- |
| `projects:all` | Unfiltered project list |
| `projects:portfolio:{id}` | Projects for one portfolio |
| `projects:id:{id}` | One project |
| `skills:all` | Unfiltered skill list |
| `skills:portfolio:{id}:level:{level}` | Skills filtered by portfolio and optional level |
| `skills:id:{id}` | One skill |
| `profile:{id}` | One profile with nested projects and skills |

A cache hit returns the stored DTO and does not query SQLite. A miss loads from the database and stores the DTO until the absolute expiration elapses.

## Invalidation and expiration

Successful project, skill, or profile writes increment a cache generation value. Later reads use the new generation and reload from SQLite. Development seed also invalidates the public cache.

When an entry expires, the next request is a miss and retrieves fresh database data. Automated tests shorten the lifetime to one second to verify that path.

## Query review

Read endpoints now:

- use `AsNoTracking`
- project directly to response DTOs
- run asynchronously
- avoid loading unused navigations

`GET /api/profiles/{id}` projects the profile, projects, and skills in one query instead of materializing tracked entities. Ownership checks use `AsNoTracking` because they only test existence.

The unique indexes on `(PortfolioUserId, Title)` and `(PortfolioUserId, Name)` already support portfolio filters. This stage adds `IX_Skills_Level` for skill-level filters.

## Instrumentation

Every API response includes:

| Header | Meaning |
| --- | --- |
| `X-SkillSnap-Duration-Ms` | Request duration |
| `X-SkillSnap-Query-Count` | EF Core commands executed for the request |
| `X-SkillSnap-Cache` | `HIT`, `MISS`, or `BYPASS` |

Login, registration, and other non-cached endpoints report `BYPASS`.

## What is not cached

The cache stores only public portfolio DTOs. It does not store passwords, password hashes, JWTs, refresh material, Identity records, or authorization decisions. Writes still go to SQLite and still require the authenticated owner or an administrator.

## Tests and measurements

```powershell
dotnet test SkillSnap.sln
dotnet build SkillSnap.Api
python benchmarks/run-performance-benchmark.py --label after --output benchmarks/results/after.json
```

See [benchmarks/01-Performance-Comparison.md](../benchmarks/01-Performance-Comparison.md) for the measured before-and-after results.
