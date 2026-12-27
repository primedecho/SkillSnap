# SkillSnap

SkillSnap is a full-stack portfolio application. Activity 1 added portfolio data models and SQLite persistence. Activity 2 adds reusable Blazor components, REST endpoints, and a live client-to-API integration.

Public repository: [https://github.com/primedecho/SkillSnap](https://github.com/primedecho/SkillSnap)

## Current status

The solution builds. The API exposes profiles, projects, and skills. The Blazor client loads that data through `ProfileService`, `ProjectService`, and `SkillService`. New projects and skills can be added from the portfolio page and are stored in SQLite. CORS allows the Blazor client development origins. Authentication is not added yet.

## Technologies

| Area | Technology |
| --- | --- |
| Runtime | .NET 11 (`global.json` pins SDK 11.0.101) |
| API | ASP.NET Core Web API with controllers |
| Client | Standalone Blazor WebAssembly |
| Persistence | Entity Framework Core with SQLite |
| API documentation | `Microsoft.AspNetCore.OpenApi` and Swagger UI |
| Tests | NUnit |

## Project structure

```text
SkillSnap/
├── SkillSnap.sln
├── SkillSnap.Api/                 ASP.NET Core Web API
│   ├── Controllers/               Projects, skills, profiles, and seed
│   ├── Contracts/                 Request and response DTOs
│   ├── Data/                      SkillSnapContext, seeder, migrations
│   ├── Models/                    PortfolioUser, Project, Skill
│   ├── Validation/                URL and skill-level validators
│   ├── Properties/
│   ├── Program.cs
│   └── appsettings*.json
├── SkillSnap.Client/              Standalone Blazor WebAssembly app
│   ├── Components/                ProfileCard, ProjectList, SkillTags
│   ├── Layout/                    Responsive shell and navigation
│   ├── Models/                    Client display and form models
│   ├── Pages/                     Home and Portfolio
│   ├── Services/                  Profile, project, and skill API clients
│   ├── Validation/                Client form validators
│   ├── Properties/
│   ├── wwwroot/
│   └── Program.cs
├── SkillSnap.Tests/               NUnit test project
├── docs/
│   ├── 01-Database-and-Models.md
│   ├── 02-Blazor-Components.md
│   ├── 03-API-Endpoints.md
│   └── 04-Full-Stack-Integration.md
├── benchmarks/                    Performance measurements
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

## Run the API

```powershell
dotnet run --project SkillSnap.Api --launch-profile http
```

Local API URLs:

- API: [http://localhost:5210](http://localhost:5210)
- OpenAPI document: [http://localhost:5210/openapi/v1.json](http://localhost:5210/openapi/v1.json)
- Swagger UI: [http://localhost:5210/swagger](http://localhost:5210/swagger)
- Seed sample data: `POST` [http://localhost:5210/api/seed](http://localhost:5210/api/seed)
- Projects: [http://localhost:5210/api/projects](http://localhost:5210/api/projects)
- Skills: [http://localhost:5210/api/skills](http://localhost:5210/api/skills)
- Profile: [http://localhost:5210/api/profiles/1](http://localhost:5210/api/profiles/1)

OpenAPI, Swagger UI, and the seed endpoint are enabled in the Development environment for local testing.

## Run the Client

Start the API first, then in a second terminal:

```powershell
dotnet run --project SkillSnap.Client --launch-profile http
```

Local client URLs:

- Home: [http://localhost:5211](http://localhost:5211)
- Portfolio: [http://localhost:5211/portfolio](http://localhost:5211/portfolio)

The client reads the API base URL from `wwwroot/appsettings.json`. CORS on the API allows `http://localhost:5211` and `https://localhost:7211`.

## Tests

```powershell
dotnet test SkillSnap.sln
```

## Documentation

- [Activity 1: Data Models and Database Foundation](docs/01-Database-and-Models.md)
- [Activity 2: Blazor Layout and Reusable Components](docs/02-Blazor-Components.md)
- [Activity 2: REST API Endpoints and CORS](docs/03-API-Endpoints.md)
- [Activity 2: Full-Stack Integration](docs/04-Full-Stack-Integration.md)

## Version control

`.gitignore` excludes build output, local database files, user secrets, and other machine-specific artifacts.
