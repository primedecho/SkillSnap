# SkillSnap

SkillSnap is a full-stack portfolio application. Activity 1 added portfolio data models and SQLite persistence. Activity 2 adds reusable Blazor layout components and REST endpoints for profiles, projects, and skills. The client still uses local sample data.

Public repository: [https://github.com/primedecho/SkillSnap](https://github.com/primedecho/SkillSnap)

## Current status

The solution builds. The API and Blazor client run independently. Controllers expose projects, skills, and public profiles. OpenAPI and Swagger UI are available in Development. On startup the API applies the `InitialCreate` migration to a local SQLite database. `POST /api/seed` inserts fictional sample data in Development only. CORS allows the Blazor client development origins. The frontend still renders local sample data and is not connected to the API yet. Authentication is not added yet.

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
│   ├── Data/                      Temporary sample portfolio data
│   ├── Layout/                    Responsive shell and navigation
│   ├── Models/                    Client display models
│   ├── Pages/                     Home and Portfolio
│   ├── Properties/
│   ├── wwwroot/
│   └── Program.cs
├── SkillSnap.Tests/               NUnit test project
├── docs/
│   ├── 01-Database-and-Models.md  Activity 1 models, schema, and seeding
│   ├── 02-Blazor-Components.md    Activity 2 components, parameters, and rendering
│   └── 03-API-Endpoints.md        Activity 2 REST endpoints, DTOs, and CORS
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

In a second terminal:

```powershell
dotnet run --project SkillSnap.Client --launch-profile http
```

Local client URLs:

- Home: [http://localhost:5211](http://localhost:5211)
- Sample portfolio: [http://localhost:5211/portfolio](http://localhost:5211/portfolio)

The API and client use separate processes and ports so each application can be started independently. The portfolio page currently uses local sample data. CORS on the API allows `http://localhost:5211` and `https://localhost:7211`.

## Tests

```powershell
dotnet test SkillSnap.sln
```

## Documentation

- [Activity 1: Data Models and Database Foundation](docs/01-Database-and-Models.md)
- [Activity 2: Blazor Layout and Reusable Components](docs/02-Blazor-Components.md)
- [Activity 2: REST API Endpoints and CORS](docs/03-API-Endpoints.md)

## Version control

`.gitignore` excludes build output, local database files, user secrets, and other machine-specific artifacts.
