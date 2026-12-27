# SkillSnap

SkillSnap is a full-stack portfolio application for the Microsoft Full-Stack Developer capstone. Visitors can browse a public developer portfolio. Registered users can create an account, sign in, and manage their own profile, projects, and skills. Administrators can manage other portfolios and seed fictional sample data in Development.

Public repository: [https://github.com/primedecho/SkillSnap](https://github.com/primedecho/SkillSnap)

The Coursera course lists five capstone activities (Capstone Parts 1 through 5). The detailed assignment text for those five parts is behind course enrollment, so this repository documents the practical requirements that were implemented and verified during staged development:

1. Data models, Entity Framework Core, and SQLite persistence
2. Reusable Blazor portfolio components
3. REST API endpoints and full-stack client integration
4. Authentication, authorization, and secured portfolio CRUD
5. Caching, query optimization, and Blazor state management

Earlier stage documents in `docs/` used Activity 1 through 4 labels. Activity 2 covered components, the REST API, and client integration. Activity 4 covered CRUD, caching, and shared state. Some earlier stage documents still describe intermediate layouts or list loads that later stages replaced. This README describes the finished application.

## Project summary

SkillSnap stores portfolio profiles, projects, and skills in SQLite. SkillSnap.Api exposes REST endpoints for public reads and authenticated writes. SkillSnap.Client is a standalone Blazor WebAssembly application that loads the public portfolio from the API and provides login, registration, and a protected management page. Public reads can be served from a short-duration memory cache. Authenticated writes require a JWT, enforce role and ownership checks on the API, persist to SQLite, and invalidate cached public responses.

The featured public portfolio uses portfolio id `1`. Sample names and projects are fictional demonstration data.

## Application architecture

```text
Browser
  └── SkillSnap.Client  (Blazor WebAssembly)
        ├── Pages: Home, Portfolio, Login, Register, Manage
        ├── Components: ProfileCard, ProjectList, SkillTags
        ├── Auth: CustomAuthenticationStateProvider, JWT local storage
        ├── Shared state: UserSessionService, PortfolioStateService
        └── HTTP: SkillSnapApi client with ApiAuthorizationHandler
                    │
                    │  Public GET and authenticated POST/PUT/DELETE
                    │  CORS allows the Blazor client origins
                    ▼
              SkillSnap.Api  (ASP.NET Core Web API)
                    ├── Controllers and DTO validation
                    ├── Identity, JWT, roles, ownership checks
                    ├── IMemoryCache for public DTO responses
                    └── SkillSnapContext (EF Core)
                              │
                              ▼
                         SQLite App_Data/skillsnap.db
```

The client and API run as separate processes on different ports. The browser treats those ports as different origins, so the API returns CORS headers for the configured client origins. An HTTPS client calls `https://localhost:7210`. An HTTP client calls `http://localhost:5210`. Use the HTTPS profiles together. The API HTTPS profile redirects HTTP requests to HTTPS, and browser fetch from the HTTP client to the HTTP API failed during development.

## Technologies used

| Area | Technology |
| --- | --- |
| Runtime | .NET 11 (`global.json` pins SDK 11.0.101) |
| API | ASP.NET Core Web API with controllers |
| Authentication | ASP.NET Core Identity and JWT bearer tokens |
| Authorization | Roles `User` and `Admin`, plus portfolio ownership checks |
| Client | Standalone Blazor WebAssembly |
| Persistence | Entity Framework Core with SQLite |
| Caching | ASP.NET Core `IMemoryCache` for public DTO responses |
| Client state | Singleton session and portfolio services |
| API documentation | `Microsoft.AspNetCore.OpenApi` and Swagger UI |
| Tests | NUnit, `WebApplicationFactory`, isolated SQLite |
| UI | Razor components, Bootstrap CSS, responsive layout |

## Project structure

```text
SkillSnap/
├── SkillSnap.sln
├── SkillSnap.Api/                 ASP.NET Core Web API
│   ├── Auth/                      JWT, roles, and ownership checks
│   ├── Caching/                   Public portfolio memory cache
│   ├── Controllers/               Auth, projects, skills, profiles, seed
│   ├── Diagnostics/               Query counts, durations, and cache headers
│   ├── Contracts/                 Request and response DTOs
│   ├── Data/                      SkillSnapContext, seeder, migrations
│   ├── Models/                    ApplicationUser, PortfolioUser, Project, Skill
│   ├── Validation/                URL and skill-level validators
│   ├── Program.cs
│   └── appsettings*.json          Issuer, audience, CORS, cache duration
├── SkillSnap.Client/              Standalone Blazor WebAssembly app
│   ├── Auth/                      JWT parsing, auth state, API bearer handler
│   ├── Components/                Profile, projects, skills, dialogs, images
│   ├── Layout/                    Header, navigation, and page shell
│   ├── Models/                    Client display, form, and session models
│   ├── Pages/                     Home, Portfolio, Login, Register, Manage
│   ├── Services/                  Auth, session, shared portfolio state, API clients
│   ├── Validation/                Client form validators
│   ├── wwwroot/                   Static assets and API URLs
│   └── Program.cs
├── SkillSnap.Tests/               NUnit test project
├── docs/                          Stage notes and final testing
├── benchmarks/                    Performance measurements and comparison
├── submission/                    Peer-review copy-ready responses
├── REFLECTION.md
├── global.json
├── dotnet-tools.json
├── .gitignore
└── README.md
```

## Data models and relationships

| Model | Purpose | Relationships |
| --- | --- | --- |
| `PortfolioUser` | Public portfolio profile | One profile has many projects and many skills. Optional link to one `ApplicationUser`. |
| `Project` | Portfolio project | Belongs to one `PortfolioUser`. Unique title per portfolio. |
| `Skill` | Named skill and level | Belongs to one `PortfolioUser`. Unique name per portfolio. Levels: Beginner, Intermediate, Advanced, Expert. |
| `ApplicationUser` | Identity account | Owns one `PortfolioUser`. Stores `PortfolioUserId`. |

Deleting a portfolio user cascades to that user's projects and skills. Deleting an Identity account sets the profile `ApplicationUserId` to null.

## Entity Framework Core and database persistence

`SkillSnapContext` inherits from `IdentityDbContext<ApplicationUser>` and exposes `PortfolioUsers`, `Projects`, and `Skills`. The default connection string is `Data Source=App_Data/skillsnap.db`. The first API run creates the `App_Data` directory, applies migrations, and seeds Identity roles.

Migrations:

- `InitialCreate`
- `AddIdentity`
- `AddSkillLevelIndex`

Indexes cover unique portfolio names, unique `ApplicationUserId`, unique project titles per portfolio, unique skill names per portfolio, and skill level. Check constraints require positive ids and valid skill levels.

Public reads use `AsNoTracking()` and project directly into response DTOs. The API and SQLite remain the durable source of truth. Local database files are gitignored and are not part of the public repository.

Development sample data can be inserted with `POST /api/seed`. That endpoint requires the Development environment and an administrator token.

## REST API endpoints

| Method | Route | Access | Result |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Anonymous | Creates a User account and linked portfolio, returns a JWT |
| `POST` | `/api/auth/login` | Anonymous | Returns a JWT for valid credentials |
| `POST` | `/api/auth/bootstrap-admin` | Development + bootstrap header | Assigns `Admin` and `User` |
| `GET` | `/api/profiles/{id}` | Anonymous | Profile with nested projects and skills |
| `PUT` | `/api/profiles/{id}` | Authenticated owner or Admin | Updates the profile |
| `GET` | `/api/projects` | Anonymous | Project list, optional `portfolioUserId` filter |
| `GET` | `/api/projects/{id}` | Anonymous | One project |
| `POST` | `/api/projects` | Authenticated | Creates a project on the allowed portfolio |
| `PUT` | `/api/projects/{id}` | Authenticated owner or Admin | Updates a project |
| `DELETE` | `/api/projects/{id}` | Authenticated owner or Admin | Deletes a project |
| `GET` | `/api/skills` | Anonymous | Skill list, optional `portfolioUserId` and `level` filters |
| `GET` | `/api/skills/{id}` | Anonymous | One skill |
| `POST` | `/api/skills` | Authenticated | Creates a skill on the allowed portfolio |
| `PUT` | `/api/skills/{id}` | Authenticated owner or Admin | Updates a skill |
| `DELETE` | `/api/skills/{id}` | Authenticated owner or Admin | Deletes a skill |
| `POST` | `/api/seed` | Development + Admin | Inserts fictional sample portfolios |

Successful creates return `201 Created`. Successful updates return `200 OK`. Successful deletes return `204 No Content`. Validation failures return `400`. Missing resources return `404`. Duplicate names or titles return `409`. Unauthenticated writes return `401`. Authenticated users who do not own the target portfolio receive `403`.

CORS policy `SkillSnapClient` allows `http://localhost:5211` and `https://localhost:7211`, including the `Authorization` header.

## Blazor components

| Component | Role |
| --- | --- |
| `ProfileCard` | Shows the profile image, name, and biography |
| `ProjectList` | Renders project cards and, on Manage, create, edit, and delete forms |
| `SkillTags` | Renders skill tags and, on Manage, create, edit, and delete forms |
| `PortfolioImage` | Resolves local demo images and falls back to placeholders |
| `LoadingIndicator` | Shows loading state while API data is fetched |
| `EmptyState` | Shows an empty portfolio section |
| `ConfirmDialog` | Confirms deletes, takes focus, and cancels on Escape |

Pages:

- `/` home
- `/portfolio` public read-only featured portfolio
- `/login` and `/register` account pages
- `/manage` protected portfolio management for the signed-in user

The current layout uses a top header with a skip link, desktop navigation, and a mobile Menu button. Components receive a `ProfileId` and load shared portfolio data from `PortfolioStateService`.

## CRUD functionality

Public portfolio pages are read-only. Signed-in users manage their own profile, projects, and skills on `/manage`.

- Create: `EditForm` posts a new project or skill. The API assigns the portfolio from the authenticated account for ordinary users.
- Read: public GET endpoints and the nested profile DTO supply current data.
- Update: profile, project, and skill forms send PUT requests and refresh shared state from the API response or a profile reload.
- Delete: confirmation dialogs call DELETE and then refresh the owning profile.

Client validation covers required fields, skill levels, image URLs, and password complexity. The API repeats those checks and remains the authority.

## Authentication and JWT configuration

Registration and login use ASP.NET Core Identity. Passwords require at least 8 characters with uppercase, lowercase, a digit, and a non-alphanumeric character. After five failed sign-in attempts, Identity locks the account for five minutes.

Successful authentication returns a JWT signed with HMAC-SHA256. Tokens include the user id, email, roles, and portfolio id. Validation requires a valid signature, issuer `SkillSnap`, audience `SkillSnap.Client`, and a valid lifetime. The default lifetime is 60 minutes. Clock skew is 30 seconds.

`appsettings.json` stores the issuer, audience, and expiration. The signing key must come from User Secrets or the `Jwt__Key` environment variable. The API refuses to start if `Jwt:Key` is missing or shorter than 32 characters.

On the client:

- `AuthService` registers, logs in, and logs out
- `CustomAuthenticationStateProvider` publishes authentication state
- `UserSessionService` stores the short-lived session in local storage under `skillsnap.auth.session`
- `ApiAuthorizationHandler` attaches `Authorization: Bearer` only to the configured SkillSnap API origins

Passwords and refresh tokens are not stored. A browser refresh restores a valid JWT. Logout, an expired token, or a `401` response clears the stored session.

## Role-based authorization and ownership checks

SkillSnap creates two roles at startup: `User` and `Admin`. New registrations receive `User`. Administrators are provisioned only in Development through `POST /api/auth/bootstrap-admin` with the `X-SkillSnap-Admin-Bootstrap` header. That key comes from User Secrets or the `AdminBootstrap__Key` environment variable.

Public GET endpoints allow anonymous access. Writes require authentication. `PortfolioAccessService` then checks:

- Ordinary users may modify only the portfolio linked to their account
- A submitted `portfolioUserId` that does not match the signed-in user's portfolio is rejected
- Administrators may modify another existing portfolio
- Seed and administrator management require the `Admin` role

`AuthorizeView` and `[Authorize]` on the client control navigation and visible forms. Those client checks are user-interface controls. SkillSnap.Api still validates the JWT, role, and ownership on every write.

## Caching strategies

Public GET responses are cached as DTOs in `IMemoryCache` for 30 seconds. Cache keys are separate for:

- all projects
- projects for one portfolio
- one project by id
- all skills
- skills for one portfolio and optional level
- one skill by id
- one profile

A cache hit returns the stored DTO and executes no database command. A miss loads from SQLite and stores the DTO. Writes and seed invalidate public portfolio cache entries by advancing a generation counter, so later reads miss and reload. Authentication endpoints are not cached. Credentials, tokens, and tracked entities are not stored in the cache.

Each API response includes:

- `X-SkillSnap-Duration-Ms`
- `X-SkillSnap-Query-Count`
- `X-SkillSnap-Cache` (`HIT`, `MISS`, or `BYPASS`)

## State management

`UserSessionService` keeps the authenticated user id, portfolio id, roles, selected project, and in-memory editing state. Editing drafts are not written to local storage.

`PortfolioStateService` keeps the latest profile DTO, including nested projects and skills, for 30 seconds unless a write forces a refresh. Concurrent callers wait on the same in-flight profile request. Components subscribe to `StateChanged` and reuse that shared DTO.

Lifetime choices:

| Service | Lifetime |
| --- | --- |
| `UserSessionService`, `CustomAuthenticationStateProvider`, `PortfolioStateService`, API client services, `ApiRequestCounter` | Singleton |
| `AuthService` | Scoped |
| `ApiAuthorizationHandler` | Transient |

Logout, a rejected session, or login as a different account clears the stored JWT, editing state, and in-memory portfolio cache. Editing state that does not match the current user and portfolio is discarded.

## Performance improvements

Backend changes:

- Public reads project DTOs with `AsNoTracking()`
- Filtered project and skill lists honor `portfolioUserId` and `level`
- Repeated public reads use the memory cache
- Query counts, durations, and cache state are instrumented

Frontend changes:

- Components share one nested profile DTO instead of issuing separate profile, project, and skill list requests
- Returning to `/portfolio` within 30 seconds reuses the client cache

## Running both applications

Prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)

```powershell
dotnet restore SkillSnap.sln
dotnet build SkillSnap.sln
```

Set local secrets before starting the API. Use your own values. Do not commit them.

```powershell
dotnet user-secrets init --project SkillSnap.Api
dotnet user-secrets set "Jwt:Key" "<at-least-32-character-secret>" --project SkillSnap.Api
dotnet user-secrets set "AdminBootstrap:Key" "<development-bootstrap-key>" --project SkillSnap.Api
```

The `Jwt__Key` and `AdminBootstrap__Key` environment variables can supply the same values.

Start the API:

```powershell
dotnet run --project SkillSnap.Api --launch-profile https
```

- HTTPS API: [https://localhost:7210](https://localhost:7210)
- OpenAPI: [https://localhost:7210/openapi/v1.json](https://localhost:7210/openapi/v1.json)
- Swagger UI: [https://localhost:7210/swagger](https://localhost:7210/swagger)

Start the client in a second terminal:

```powershell
dotnet run --project SkillSnap.Client --launch-profile https
```

- Home: [https://localhost:7211](https://localhost:7211)
- Portfolio: [https://localhost:7211/portfolio](https://localhost:7211/portfolio)
- Login: [https://localhost:7211/login](https://localhost:7211/login)
- Register: [https://localhost:7211/register](https://localhost:7211/register)
- Manage: [https://localhost:7211/manage](https://localhost:7211/manage)

The local SQLite database is created on first API start. It is not committed.

## Automated testing

```powershell
dotnet test SkillSnap.sln
```

Stop a running SkillSnap.Api process first if the test build cannot copy `SkillSnap.Api.exe`. Tests use isolated SQLite databases and test-only JWT and bootstrap keys from `SkillSnap.Tests/SkillSnapApiFactory.cs`. Those test keys are not the development signing secrets.

Release builds:

```powershell
dotnet build SkillSnap.Api/SkillSnap.Api.csproj -c Release
dotnet build SkillSnap.Client/SkillSnap.Client.csproj -c Release
```

## Actual test and benchmark results

Current automated tests after this documentation pass:

Debug:

| Result | Count |
| --- | --- |
| Passed | 26 |
| Failed | 0 |
| Skipped | 0 |
| Total | 26 |

Release:

| Result | Count |
| --- | --- |
| Passed | 26 |
| Failed | 0 |
| Skipped | 0 |
| Total | 26 |

The 26 tests cover database foundation, API endpoints and CORS, authentication and authorization, CRUD and ownership, and caching. No tests failed. No tests were skipped.

Final quality-assurance results recorded in `docs/10-Final-Testing.md`:

- Debug and Release NUnit runs: 26 passed, 0 failed, 0 skipped
- Release builds of the API and client: 0 warnings, 0 errors
- Live HTTPS API checks: 40 passed
- Persistence after an API restart: 7 passed
- Live cache check: cold profile read `MISS` with 1 query and 91.871 ms; immediate repeat `HIT` with 0 queries and 0.386 ms; 31 seconds later `MISS` with 1 query and 1.254 ms
- First `/portfolio` visit: 1 `GET /api/profiles/1`
- `/manage` refresh: 1 `GET /api/profiles/20`

Performance comparison from `benchmarks/01-Performance-Comparison.md`, measured on `DESKTOP-CR2F9M3` with 40 portfolios, 320 projects, and 240 skills, 20 warmup requests, and 80 measured requests:

| Measurement | Before | After |
| --- | --- | --- |
| Logged database commands during warmup and measured requests | 700 | 7 |
| Database commands on a cache hit | 1 per request | 0 |
| `GET /api/profiles/1` avg / p50 / p95 (ms) | 25.013 / 26.781 / 38.135 | 18.079 / 14.823 / 33.851 |

Before the change, `portfolioUserId` and `level` query values were ignored. After the change, those URLs returned only the matching rows. Local HTTPS overhead is a large part of every duration sample. These samples are sequential local requests, not a production capacity test.

Client request counts from `docs/09-State-Management.md`:

| Flow | Before | After |
| --- | --- | --- |
| First visit to `/portfolio` | 3 | 1 |
| Leave `/portfolio` and return within 30 seconds | 3 more requests | 0 additional requests |
| Open `/manage` | 4 | 1 |

## Known security limitations

- Locally issued JWTs are for this educational application. They are not a production identity provider.
- The access token is stored in browser local storage. Any script on the same origin can read that token.
- SkillSnap does not issue refresh tokens. Sessions last for the JWT lifetime.
- Client-side `[Authorize]` and hidden forms do not protect the API. The API remains the authority.
- The development administrator bootstrap endpoint and seed endpoint are Development-only classroom tools.
- The in-memory cache is process-local and is not a distributed production cache.
- CORS is configured for the local Blazor development origins.
- Identity email confirmation is not required.
- Test fixtures include a sample password that satisfies the Identity policy and isolated test keys. Those values are for automated tests, not live accounts or production secrets.
- The public repository does not contain the development JWT signing secret, administrator bootstrap secret, or local SQLite database.

## Future improvements

- Replace local-storage JWTs with a production identity provider and Secure HttpOnly cookies
- Add refresh-token rotation and server-side session revocation
- Host the API and client outside localhost, with production CORS origins and HTTPS
- Move from local SQLite to a server database
- Use a distributed cache if the API is scaled to more than one process
- Add email confirmation and password reset
- Support image upload instead of image URLs
- Give each user a public portfolio URL
- Add rate limiting on authentication endpoints
- Add continuous integration for tests and Release builds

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
- [Development reflection](REFLECTION.md)
- [Peer-review submission files](submission/README.md)

## Version control

`.gitignore` excludes build output, local database files, user secrets, and other machine-specific artifacts.
