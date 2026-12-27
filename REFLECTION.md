# Development reflection

SkillSnap was built as a staged full-stack capstone in this repository. Each stage was implemented, verified locally, documented, committed, and pushed before the next stage started. The public repository is [https://github.com/primedecho/SkillSnap](https://github.com/primedecho/SkillSnap).

The Coursera course lists five capstone activities, Capstone Parts 1 through 5. The detailed assignment pages for those parts were not available in this repository. This reflection therefore follows the five practical areas that were actually completed and verified:

1. Data models, Entity Framework Core, and SQLite
2. Reusable Blazor portfolio components
3. REST API endpoints and full-stack integration
4. Authentication, authorization, and secured portfolio CRUD
5. Caching, query optimization, and Blazor state management

During development, the staged requests used Activity 1 through 4 labels. Activity 2 covered components, the REST API, and client integration. Activity 4 covered CRUD, caching, and shared state. UI polish and a final quality-assurance pass followed those stages.

## How AI assistance was used

This project was developed with an AI coding assistant in the editor. The assistant drafted models, controllers, Blazor components, tests, and documentation from the staged requirements. Each suggestion was kept only after a local build, automated test, live API response, or browser check confirmed the behavior.

The assistant was useful for scaffolding repetitive ASP.NET Core and Blazor code, writing NUnit coverage, and keeping stage notes aligned with the current code. It also produced incorrect or incomplete first attempts that had to be corrected after running the applications. Those corrections are listed under each activity.

Microsoft Copilot is mentioned in the public course description. This repository's development history records the in-editor coding assistant used for these staged sessions. It does not record Microsoft Copilot as the tool that implemented SkillSnap.

## Practical activity 1: data models and database foundation

The first activity added `PortfolioUser`, `Project`, and `Skill`, `SkillSnapContext`, SQLite persistence, the `InitialCreate` migration, and a Development-only seed endpoint.

AI assistance drafted the model classes, data annotations, relationship configuration, migration, seeder, and `docs/01-Database-and-Models.md`. It also proposed isolated SQLite tests for table creation, seeding, idempotent seed, and cascade delete.

Challenges and corrections:

- Inspecting the SQLite file from Windows PowerShell failed with a `Microsoft.Data.Sqlite` type-initializer error. The database was inspected with Python instead.
- Production `POST /api/seed` returned `404`, which confirmed the Development-only convention.
- Later authentication work added `ApplicationUser`, `IdentityDbContext`, and the `AddIdentity` migration. Seed later required an administrator token. Those later changes kept the original models and relationships.

Suggestions evaluated:

- Keep generated `App_Data/skillsnap.db` files out of git. Accepted, and `.gitignore` excludes local databases.
- Use cascade delete from a portfolio user to projects and skills. Accepted, and covered by `DeletingUser_CascadesToProjectsAndSkills`.

Lessons:

- Model annotations and Fluent API configuration both need to agree on required fields, lengths, and foreign keys.
- A seed endpoint is useful for local demonstration only when it cannot run in Production.

## Practical activity 2: reusable Blazor components

The second activity added `ProfileCard`, `ProjectList`, and `SkillTags`, a portfolio page, navigation, and a responsive layout. That first UI stage used fictional sample data and did not call the API yet.

AI assistance drafted the components, parameters, loops, sample models, and `docs/02-Blazor-Components.md`. The client was opened in the browser to confirm that the sample profile, projects, and skills rendered.

Challenges and corrections:

- The first layout used a Blazor sidebar. Later polish replaced that with a top header, skip link, and mobile Menu button. `docs/02-Blazor-Components.md` still describes the intermediate sample-data stage.
- Sample `example.com` image URLs did not produce local images. Later work added local SVG assets and `PortfolioImage` fallbacks.

Suggestions evaluated:

- Keep the first UI independent of the API so components could be reviewed before integration. Accepted for that stage.
- Reuse the same three components on the public portfolio and later on the manage page. Accepted.

Lessons:

- Reusable components need a clear `ProfileId` contract so the same markup can serve public and authenticated pages.
- Sample data is a temporary layout aid. The finished client loads API data.

## Practical activity 3: REST API and full-stack integration

This activity added Projects, Skills, and Profiles controllers, DTOs, validation, CORS for the actual client origins, client services, `HttpClient` registration, and live portfolio data. The client later replaced sample data with API responses and added create forms.

AI assistance drafted controllers, request and response DTOs, CORS configuration, client services, loading and error states, and `docs/03-API-Endpoints.md` plus `docs/04-Full-Stack-Integration.md`. Endpoints were called locally, and the Blazor portfolio was opened against the running API.

Challenges and corrections:

- The API HTTPS profile redirects HTTP requests to HTTPS. Browser calls from the HTTP client to `http://localhost:5210` failed. The working local pair is the HTTPS client on `https://localhost:7211` talking to `https://localhost:7210`.
- `WebApplicationFactory` tests log `Failed to determine the https port for redirect.` The tests still passed.
- After rebuilds, the client sometimes requested leftover hashed static assets and received `404`. Restarting the client after a rebuild cleared that.
- Port `7211` was sometimes held by a leftover client process and had to be released before a fresh run.

Suggestions evaluated:

- Return DTOs instead of tracked entities so JSON does not include circular navigation properties. Accepted.
- Restrict CORS to `http://localhost:5211` and `https://localhost:7211`. Accepted, and covered by `Cors_AllowsConfiguredClientOrigin_AndRejectsOthers`.
- Reject unsafe image URL schemes. Accepted, and covered by API tests.

Lessons:

- Separate client and API ports require explicit CORS origins that match the URLs actually used in the browser.
- HTTPS redirection can break a mixed HTTP client and HTTPS API setup even when both processes are running.
- The API and SQLite became the source of truth as soon as the client stopped using sample data.

## Practical activity 4: authentication, authorization, and secured CRUD

This activity added ASP.NET Core Identity, `ApplicationUser`, JWT login and registration, `User` and `Admin` roles, ownership checks, Swagger bearer support, Blazor login and registration, a persistent session, protected manage pages, and complete project, skill, and profile CRUD.

AI assistance drafted the Identity configuration, token service, authorization service, client authentication state, manage forms, delete confirmation, tests, and `docs/05` through `docs/07`. Live HTTPS checks covered guest writes, owner CRUD, another user's `403`, invalid tokens, expired tokens, and administrator access.

Challenges and corrections:

- The first authenticated skill save redirected to login and cleared the session. `ApiAuthorizationHandler` resolved a different scoped `UserSessionService` than the UI, so the bearer token was not attached. Public reads still worked. Making `UserSessionService` and `CustomAuthenticationStateProvider` singletons fixed the write path.
- After that change, the client crashed on startup because `AuthService` was a singleton that depended on scoped `SkillSnapApiClient`. `AuthService` was returned to scoped lifetime.
- `MainLayout` first injected `IHostEnvironment`, which did not compile, then `IWebAssemblyHostEnvironment`, which crashed at runtime. The layout now uses `Navigation.BaseUri`.
- Wrapping an `EditForm` in `AuthorizeView` caused an `RZ9999` context collision. The fix used `<Authorized Context="authState">`.
- Running SkillSnap.Api locked `SkillSnap.Api.exe`, so test and CRUD builds failed until the API process was stopped.
- Final quality assurance found that the delete confirmation did not take focus and Escape did not cancel it. `ConfirmDialog` was added. Register validation also used raw property names until display names were added.

Suggestions evaluated:

- Store the JWT signing key in User Secrets or an environment variable, and refuse startup when the key is missing or shorter than 32 characters. Accepted.
- Keep public reads anonymous and require authentication for writes. Accepted.
- Treat client `[Authorize]` as a navigation control and keep ownership checks on the API. Accepted.
- Store the access token in local storage for this classroom app. Accepted for the course flow, and documented as a production limitation in `docs/06-Blazor-Authentication.md`.

Lessons:

- In Blazor WebAssembly, dependency-injection lifetime mismatches can drop authentication headers even when login itself succeeds.
- Authorization must be enforced on the API. Hidden buttons do not protect another user's portfolio.
- Ownership checks have to use the authenticated account, and they have to reject a spoofed `portfolioUserId`.

## Practical activity 5: caching, query optimization, and shared state

This activity added `IMemoryCache` for public DTO responses, cache invalidation on writes, query and duration headers, Entity Framework read optimizations, a skill-level index, shared Blazor state, and measured request-count reductions.

AI assistance drafted `PortfolioCacheService`, cache keys, instrumentation, the benchmark script, `PortfolioStateService`, shared component loads, and `docs/08`, `docs/09`, and `benchmarks/01-Performance-Comparison.md`. Measurements were collected from the actual benchmark script and from browser resource timing.

Challenges and corrections:

- `QueryCountInterceptor` used `AsyncLocal`, which did not flow into the test request. Tests reported a query count of `0` even when Entity Framework ran. The count was moved to `HttpContext.Items` through `IHttpContextAccessor`.
- The first after-benchmark run returned an empty project list because the wait probe cached `GET /api/projects` before the SQL seed finished. The wait probe was changed to `GET /api/projects/0`, which returns `400` and is not cached, and the after measurements were rerun.
- Before caching, `portfolioUserId` and `level` filters were ignored. Those URLs returned the full lists. The controllers now apply the filters and use separate cache keys.
- Shared state originally left ProfileCard, SkillTags, ProjectList, and Manage issuing separate list requests. Components now load one nested profile DTO.

Suggestions evaluated:

- Cache response DTOs, not tracked entities. Accepted.
- Keep authentication responses out of the cache. Accepted, and covered by `AuthenticationEndpoints_AreNotCached`.
- Invalidate public cache entries on every portfolio write. Accepted.
- Keep SQLite and the API as the source of truth, with a 30-second client cache as a convenience. Accepted.
- Clear private editing state on logout or account change, and keep editing drafts out of local storage. Accepted.

Lessons:

- Instrumentation has to be verified with a failing test. A query counter that always returns zero can look like a cache hit.
- Cache keys must include every filter that changes the response.
- Frontend request reduction is real only when measured. After shared state, the first `/portfolio` visit used one profile request instead of three, and opening `/manage` used one profile request instead of four.

## Later polish and final testing

After the five practical areas were complete, the interface was restyled into a consistent responsive portfolio layout with local placeholder images. Final quality assurance then ran both applications, NUnit tests, Release builds, live HTTPS API checks, persistence checks after an API restart, cache checks, and browser checks on desktop and mobile.

The assistant helped identify leftover scaffold files, unused client methods, and unused Bootstrap JavaScript. Those leftovers were removed after the product tests still passed. The final documented NUnit result was 26 passed, 0 failed, and 0 skipped. This documentation pass reran the same suite in Debug and Release and again recorded 26 passed, 0 failed, and 0 skipped.

## What I would keep from this process

The staged commits made each activity reviewable. Running both applications after every stage caught integration problems that a successful build did not show. AI assistance sped up implementation and documentation, and the useful check was always the same: build it, run it, test the unauthorized path, and confirm the saved SQLite data.