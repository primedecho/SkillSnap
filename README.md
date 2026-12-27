# SkillSnap

SkillSnap is a full-stack portfolio application. This initial stage creates the solution, API, Blazor WebAssembly client, and NUnit test project. Application functionality is not implemented yet.

Public repository: [https://github.com/primedecho/SkillSnap](https://github.com/primedecho/SkillSnap)

## Current status

The solution builds. The API and Blazor client run independently. Controllers are enabled, OpenAPI is generated, and Swagger UI is available in Development. Shared models, persistence, authentication, and client-to-API integration are not added yet.

## Technologies

| Area | Technology |
| --- | --- |
| Runtime | .NET 11 (`global.json` pins SDK 11.0.101) |
| API | ASP.NET Core Web API with controllers |
| Client | Standalone Blazor WebAssembly |
| API documentation | `Microsoft.AspNetCore.OpenApi` and Swagger UI |
| Tests | NUnit |

## Project structure

```text
SkillSnap/
├── SkillSnap.sln
├── SkillSnap.Api/                 ASP.NET Core Web API
│   ├── Controllers/               Template weather controller
│   ├── Properties/
│   ├── Program.cs
│   └── appsettings*.json
├── SkillSnap.Client/              Standalone Blazor WebAssembly app
│   ├── Layout/
│   ├── Pages/
│   ├── Properties/
│   ├── wwwroot/
│   └── Program.cs
├── SkillSnap.Tests/               NUnit test project
├── docs/                          Design notes and stage documentation
├── benchmarks/                    Performance measurements
├── submission/                    Course submission artifacts
├── global.json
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

## Run the API

```powershell
dotnet run --project SkillSnap.Api --launch-profile http
```

Local API URLs:

- API: [http://localhost:5210](http://localhost:5210)
- OpenAPI document: [http://localhost:5210/openapi/v1.json](http://localhost:5210/openapi/v1.json)
- Swagger UI: [http://localhost:5210/swagger](http://localhost:5210/swagger)

OpenAPI and Swagger UI are enabled in the Development environment for local testing.

## Run the Client

In a second terminal:

```powershell
dotnet run --project SkillSnap.Client --launch-profile http
```

Local client URL:

- Client: [http://localhost:5211](http://localhost:5211)

The API and client use separate processes and ports so each application can be started independently.

## Tests

```powershell
dotnet test SkillSnap.sln
```

## Version control

`.gitignore` excludes build output, local database files, user secrets, and other machine-specific artifacts.
