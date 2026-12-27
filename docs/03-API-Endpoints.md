# Activity 2: REST API Endpoints and CORS

This stage exposes SkillSnap portfolio data through ASP.NET Core controllers. The Blazor client is still using local sample data. Authentication is not part of this stage.

## Controllers

| Controller | Route prefix | Responsibility |
| --- | --- | --- |
| `ProjectsController` | `/api/projects` | List and create projects |
| `SkillsController` | `/api/skills` | List and create skills |
| `ProfilesController` | `/api/profiles` | Return one public profile with related projects and skills |
| `SeedController` | `/api/seed` | Development-only sample data seeding |

Each controller receives `SkillSnapContext` through constructor injection and uses asynchronous EF Core calls such as `ToListAsync`, `AnyAsync`, `FirstOrDefaultAsync`, and `SaveChangesAsync`.

## Endpoints

| Method | Path | Success | Typical errors |
| --- | --- | --- | --- |
| `GET` | `/api/projects` | `200` with project DTOs | none |
| `POST` | `/api/projects` | `201` with the created project | `400` validation, `409` duplicate title |
| `GET` | `/api/skills` | `200` with skill DTOs | none |
| `POST` | `/api/skills` | `201` with the created skill | `400` validation, `409` duplicate name |
| `GET` | `/api/profiles/{id}` | `200` with profile, projects, and skills | `400` invalid id, `404` missing profile |

`GET /api/profiles/{id}` returns the public profile fields plus nested project and skill collections. It does not return Identity or authentication data.

## DTOs

Request and response contracts live in `SkillSnap.Api/Contracts`.

| DTO | Direction | Purpose |
| --- | --- | --- |
| `CreateProjectRequest` | request | Title, description, image URL, portfolio user id |
| `ProjectResponse` | response | Persisted project fields |
| `CreateSkillRequest` | request | Name, level, portfolio user id |
| `SkillResponse` | response | Persisted skill fields |
| `ProfileResponse` | response | Public profile plus nested projects and skills |

Controllers map entities to response DTOs instead of returning EF entities. That keeps JSON payloads stable and avoids circular graphs such as `Project.PortfolioUser.Projects`.

## Validation

Server-side validation covers:

- required fields and text lengths on titles, descriptions, bios, names, and URLs
- skill levels: `Beginner`, `Intermediate`, `Advanced`, `Expert` (case-insensitive on input, stored in canonical form)
- portfolio references: `PortfolioUserId` must be greater than 0 and must exist
- image URLs: absolute `http` or `https` URLs only

Unsafe schemes such as `javascript:`, `data:`, and `file:` are rejected with `400 Bad Request`. Duplicate project titles or skill names for the same portfolio return `409 Conflict`.

Invalid model state is returned as a validation problem. Missing profiles return `404 Not Found`.

## CORS

The API allows only the SkillSnap client development origins from `appsettings.json`:

- `http://localhost:5211`
- `https://localhost:7211`

Those values match `SkillSnap.Client/Properties/launchSettings.json`. The policy allows the headers and methods the client needs and does not use `AllowAnyOrigin`.

`UseCors("SkillSnapClient")` runs before authorization and controller mapping so browser preflight requests receive the configured headers.

## Example requests

```powershell
dotnet run --project SkillSnap.Api --launch-profile http
Invoke-RestMethod -Method Post -Uri http://localhost:5210/api/seed
Invoke-RestMethod -Uri http://localhost:5210/api/projects
Invoke-RestMethod -Uri http://localhost:5210/api/profiles/1
```

Create a project:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5210/api/projects -ContentType "application/json" -Body '{"title":"Northwind Atlas","description":"A documentation site that turns API notes into searchable guides.","imageUrl":"https://example.com/images/northwind-atlas.png","portfolioUserId":1}'
```

Swagger UI: [http://localhost:5210/swagger](http://localhost:5210/swagger)

## Tests

```powershell
dotnet test SkillSnap.sln
```

Automated tests start the API against an isolated SQLite database and cover:

- `GET` and `POST` for projects and skills
- profile retrieval with nested projects and skills
- invalid image URL schemes, missing portfolio references, and invalid skill levels
- CORS allow and deny behavior for configured versus unknown origins
