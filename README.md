# SkillSnap

SkillSnap is a full-stack portfolio application. Activity 1 added portfolio data models and SQLite persistence. Activity 2 adds reusable Blazor components, REST endpoints, and a live client-to-API integration. Activity 3 adds Identity, JWT authentication, portfolio authorization, and Blazor login. Activity 4 completes secured project, skill, and profile management, then adds public-read caching, query optimization, and shared Blazor state.

Public repository: [https://github.com/primedecho/SkillSnap](https://github.com/primedecho/SkillSnap)

## Current status

The solution builds. The API exposes profiles, projects, and skills, including GET, PUT, and DELETE by id. Public reads stay anonymous and can be served from a short-duration memory cache of response DTOs. Creating or changing portfolio content requires a JWT, and ownership comes from the authenticated account. Writes invalidate the public cache. The Blazor client can register, log in, restore a short-lived session, and add, edit, or delete the signed-in user's projects and skills. Shared client state reuses loaded portfolio data across components and clears private editing state on logout or account change. The interface uses a consistent responsive layout for the public portfolio, account pages, and management dashboard. The API still authorizes every write. CORS allows the Blazor client development origins. Final integration and regression results are recorded in `docs/10-Final-Testing.md`.

## Technologies

| Area | Technology |
| --- | --- |
| Runtime | .NET 11 (`global.json` pins SDK 11.0.101) |
| API | ASP.NET Core Web API with controllers |
| Authentication | ASP.NET Core Identity and JWT bearer tokens |
| Client | Standalone Blazor WebAssembly |
| Persistence | Entity Framework Core with SQLite |
| API documentation | `Microsoft.AspNetCore.OpenApi` and Swagger UI |
| Tests | NUnit |

## Project structure

```text
SkillSnap/
├── SkillSnap.sln
├── SkillSnap.Api/                 ASP.NET Core Web API
│   ├── Auth/                      JWT, roles, and ownership checks
│   ├── Caching/                   Public portfolio memory cache
│   ├── Controllers/               Auth, projects, skills, profiles, and seed
│   ├── Diagnostics/               Query counts, durations, and cache headers
│   ├── Contracts/                 Request and response DTOs
│   ├── Data/                      SkillSnapContext, seeder, migrations
│   ├── Models/                    ApplicationUser, PortfolioUser, Project, Skill
│   ├── Validation/                URL and skill-level validators
│   ├── Properties/
│   ├── Program.cs
│   └── appsettings*.json
├── SkillSnap.Client/              Standalone Blazor WebAssembly app
│   ├── Auth/                      JWT parsing, auth state, and API bearer handler
│   ├── Components/                ProfileCard, ProjectList, SkillTags
│   ├── Layout/                    Responsive shell and navigation
│   ├── Models/                    Client display, form, and session models
│   ├── Pages/                     Home, Portfolio, Login, Register, and Manage
│   ├── Services/                  Auth, session, shared portfolio state, and API clients
│   ├── Validation/                Client form validators
│   ├── Properties/
│   ├── wwwroot/
│   └── Program.cs
├── SkillSnap.Tests/               NUnit test project
├── docs/
│   ├── 01-Database-and-Models.md
│   ├── 02-Blazor-Components.md
│   ├── 03-API-Endpoints.md
│   ├── 04-Full-Stack-Integration.md
│   ├── 05-Authentication-and-Authorization.md
│   ├── 06-Blazor-Authentication.md
│   ├── 07-CRUD-Functionality.md
│   ├── 08-Caching-and-Optimization.md
│   ├── 09-State-Management.md
│   └── 10-Final-Testing.md
├── benchmarks/                    Performance measurements and comparison
├── submission/                    Course submission artifacts
├── global.json
├── dotnet-tools.json
├── .gitignore
└── README.md
```

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)

## Build

```powershell
dotnet restore SkillSnap.sln
dotnet build SkillSnap.sln
```

## Database

```powershell
dotnet tool restore
dotnet ef database update --project SkillSnap.Api --startup-project SkillSnap.Api
```

The first API run creates `SkillSnap.Api/App_Data/skillsnap.db` and applies migrations. That database file is local and is not committed.

## Secrets

JWT signing keys and the development administrator bootstrap key must stay out of source control:

```powershell
dotnet user-secrets init --project SkillSnap.Api
dotnet user-secrets set "Jwt:Key" "<at-least-32-character-secret>" --project SkillSnap.Api
dotnet user-secrets set "AdminBootstrap:Key" "<development-bootstrap-key>" --project SkillSnap.Api
```

The `Jwt__Key` and `AdminBootstrap__Key` environment variables can supply the same values.

## Run the API

```powershell
dotnet run --project SkillSnap.Api --launch-profile https
```

Local API URLs:

- HTTPS API: [https://localhost:7210](https://localhost:7210)
- HTTP API: [http://localhost:5210](http://localhost:5210)
- OpenAPI document: [https://localhost:7210/openapi/v1.json](https://localhost:7210/openapi/v1.json)
- Swagger UI: [https://localhost:7210/swagger](https://localhost:7210/swagger)
- Register: `POST` [https://localhost:7210/api/auth/register](https://localhost:7210/api/auth/register)
- Login: `POST` [https://localhost:7210/api/auth/login](https://localhost:7210/api/auth/login)
- Projects: [https://localhost:7210/api/projects](https://localhost:7210/api/projects)
- Project by id: [https://localhost:7210/api/projects/1](https://localhost:7210/api/projects/1)
- Skills: [https://localhost:7210/api/skills](https://localhost:7210/api/skills)
- Skill by id: [https://localhost:7210/api/skills/1](https://localhost:7210/api/skills/1)
- Profile: [https://localhost:7210/api/profiles/1](https://localhost:7210/api/profiles/1)

OpenAPI and Swagger UI are enabled in the Development environment. `POST /api/seed` is Development-only and requires an administrator token. Locally issued JWTs are for education, not a production identity provider.

## Run the Client

Start the API first, then in a second terminal:

```powershell
dotnet run --project SkillSnap.Client --launch-profile https
```

Local client URLs:

- Home: [https://localhost:7211](https://localhost:7211)
- Portfolio: [https://localhost:7211/portfolio](https://localhost:7211/portfolio)
- Login: [https://localhost:7211/login](https://localhost:7211/login)
- Register: [https://localhost:7211/register](https://localhost:7211/register)
- Manage: [https://localhost:7211/manage](https://localhost:7211/manage)

The client reads the API base URL from `wwwroot/appsettings.json`. An HTTPS client calls `https://localhost:7210`. CORS on the API allows `http://localhost:5211` and `https://localhost:7211`. Use the HTTPS profiles together so the browser is not redirected from the HTTP API to HTTPS during login.

## Tests

```powershell
dotnet test SkillSnap.sln
```

## Documentation

- [Activity 1: Data Models and Database Foundation](docs/01-Database-and-Models.md)
- [Activity 2: Blazor Layout and Reusable Components](docs/02-Blazor-Components.md)
- [Activity 2: REST API Endpoints and CORS](docs/03-API-Endpoints.md)
- [Activity 2: Full-Stack Integration](docs/04-Full-Stack-Integration.md)
- [Activity 3: Authentication and Authorization](docs/05-Authentication-and-Authorization.md)
- [Activity 3: Blazor Authentication](docs/06-Blazor-Authentication.md)
- [Activity 4: Portfolio CRUD Functionality](docs/07-CRUD-Functionality.md)
- [Activity 4: Caching and Query Optimization](docs/08-Caching-and-Optimization.md)
- [Activity 4: Blazor State Management](docs/09-State-Management.md)
- [Final testing](docs/10-Final-Testing.md)
- [Performance comparison](benchmarks/01-Performance-Comparison.md)

## Version control

`.gitignore` excludes build output, local database files, user secrets, and other machine-specific artifacts.
