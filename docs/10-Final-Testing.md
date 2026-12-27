# Final testing

This document records the final SkillSnap quality assurance pass. The API and Blazor client were run together on the HTTPS development profiles:

- API: [https://localhost:7210](https://localhost:7210)
- Client: [https://localhost:7211](https://localhost:7211)

Automated tests used isolated SQLite databases. Live checks used the local development database. Secrets, tokens, and bootstrap keys are omitted.

## Automated NUnit tests

Command:

```powershell
dotnet test SkillSnap.sln
```

### First run, before cleanup

Debug configuration, detailed logger:

| Result | Count |
| --- | --- |
| Passed | 27 |
| Failed | 0 |
| Skipped | 0 |
| Total | 27 |

That run still included the leftover scaffold test `SolutionScaffoldTests.TestProjectLoads`, which always passed and did not exercise SkillSnap behavior.

Release configuration of the same suite: 27 passed, 0 failed, 0 skipped.

### Final run, after cleanup

The scaffold test was removed. The remaining 26 tests cover the product.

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

Passed tests:

| Area | Test |
| --- | --- |
| Database | `InitialCreate_CreatesExpectedTablesAndForeignKeys` |
| Database | `Seed_PersistsProfilesProjectsAndSkills` |
| Database | `Seed_IsIdempotent` |
| Database | `DeletingUser_CascadesToProjectsAndSkills` |
| API | `GetProjects_ReturnsSeededProjects` |
| API | `PostProject_CreatesProject_AndRejectsUnsafeUrls` |
| API | `GetSkills_ReturnsSeededSkills` |
| API | `PostSkill_CreatesSkill_AndRejectsInvalidLevel` |
| API | `GetProfile_ReturnsPublicProfileWithProjectsAndSkills` |
| API | `Cors_AllowsConfiguredClientOrigin_AndRejectsOthers` |
| Auth | `Register_CreatesUserRoleAndLinkedPortfolio` |
| Auth | `Register_RejectsWeakPassword` |
| Auth | `Login_SucceedsWithValidCredentials_AndRejectsInvalidOnes` |
| Auth | `Login_LocksAccountAfterRepeatedFailures` |
| Auth | `PublicReads_RemainAnonymous_AndWritesRequireAuthentication` |
| Auth | `TokenValidation_RejectsInvalidSignatureIssuerAudienceAndExpiry` |
| Auth | `Ownership_AllowsOwnChanges_AndRejectsSpoofedPortfolioIds` |
| Auth | `Admin_CanManageAnotherUsersPortfolio_AndSeedRequiresAdmin` |
| Auth | `BootstrapAdmin_RejectsMissingOrInvalidKey` |
| CRUD | `ProjectsAndSkills_SupportGetByIdUpdateAndDelete` |
| CRUD | `OrdinaryUser_CannotModifyAnotherUsersResourcesByChangingIds` |
| Cache | `PublicReads_CacheDtoResponses_AndSkipTheDatabaseOnHit` |
| Cache | `FilteredRequests_UseSeparateCacheKeys` |
| Cache | `Writes_InvalidateCachedPublicReads` |
| Cache | `ExpiredCache_ReloadsFromTheDatabase` |
| Cache | `AuthenticationEndpoints_AreNotCached` |

No tests failed. No tests were skipped.

## Release builds

```powershell
dotnet build SkillSnap.Api/SkillSnap.Api.csproj -c Release
dotnet build SkillSnap.Client/SkillSnap.Client.csproj -c Release
```

Both Release builds succeeded with 0 warnings and 0 errors, including after the cleanup changes.

## Live API checks

Forty live HTTPS API checks passed and none failed.

| Check | Result |
| --- | --- |
| `GET /api/profiles/1` returned Maya Chen with nested projects and skills | Passed |
| `GET /api/projects?portfolioUserId=1` returned the featured projects | Passed |
| `GET /api/skills?portfolioUserId=1` returned the featured skills | Passed |
| Repeated public profile read returned `X-SkillSnap-Cache: HIT` and `X-SkillSnap-Query-Count: 0` | Passed |
| Registration created an account, `User` role, and portfolio | Passed |
| Second user registration succeeded | Passed |
| Invalid credentials returned `401` | Passed |
| Valid login returned `200` | Passed |
| Guest project, skill, and profile writes returned `401` | Passed |
| Invalid token returned `401` | Passed |
| Expired signed token returned `401` | Passed |
| Owner create, read, update, and delete for a project | Passed |
| Owner create, read, update, and delete for a skill | Passed |
| Owner profile update | Passed |
| Cache invalidation after a profile write returned `MISS` | Passed |
| Another user received `403` for create, update, delete, and profile writes on the owner's portfolio | Passed |
| Ordinary user `POST /api/seed` returned `403` | Passed |
| Admin bootstrap assigned `Admin` and `User` | Passed |
| Admin updated another user's skill | Passed |
| Admin `POST /api/seed` returned `200` | Passed |
| Unsafe project image URL returned `400` | Passed |
| Unknown skill level returned `400` | Passed |
| Weak registration password returned `400` | Passed |
| Deleted project and skill reads returned `404` | Passed |
| Cache expiration after 31 seconds returned `MISS` and reloaded from SQLite | Passed |

## Persistence after an API restart

The API process was stopped and started again. Seven persistence checks passed:

| Check | Result |
| --- | --- |
| Featured profile remained Maya Chen with 4 projects and 4 skills | Passed |
| Updated owner profile name and biography remained | Passed |
| Browser-updated biography remained | Passed |
| Owner account still logged in with the `User` role and the same portfolio id | Passed |
| Second user account still logged in with the `User` role | Passed |
| Administrator account still logged in with `Admin` and `User` | Passed |
| Browser QA account still logged in with the same portfolio id | Passed |

## Cache, queries, and frontend requests

Measured on the live HTTPS API:

| Observation | Result |
| --- | --- |
| First public `GET /api/profiles/1` after a cold start | `MISS`, 1 query, 91.871 ms |
| Immediate repeat of that read | `HIT`, 0 queries, 0.386 ms |
| Profile read after a write | `MISS` |
| Profile read 31 seconds after a cached hit | `MISS`, 1 query, 1.254 ms |
| Later cached hit | `HIT`, 0 queries, 0.304 ms |

The public profile endpoint loads the profile, projects, and skills in one instrumented query on a miss, then serves later reads from the DTO cache until expiration or invalidation.

Browser resource timing on the HTTPS client:

| Flow | API requests |
| --- | --- |
| First visit to `/portfolio` | 1 (`GET /api/profiles/1`) |
| Refresh of `/manage` | 1 (`GET /api/profiles/20`) |

Those counts match the shared-state design from Activity 4: components reuse the nested profile DTO instead of issuing separate profile, project, and skill list requests.

## Browser and user experience checks

| Check | Result |
| --- | --- |
| Public portfolio showed Maya Chen, four skills, four projects, and local images | Passed |
| Profile, project, and skill images loaded with non-zero natural sizes | Passed |
| Desktop portfolio and manage layouts rendered the header, cards, tags, and forms | Passed |
| Mobile 390×844 layout showed the Menu button, stacked profile card, and wrapped skill tags | Passed |
| Mobile Menu opened Home, Portfolio, Login or Manage, and Register | Passed |
| Guest `/manage` redirected to `/login?returnUrl=manage` | Passed |
| Empty login and register submits showed required-field validation | Passed |
| Invalid login credentials showed `The email or password is incorrect.` | Passed |
| Registration signed the new account in and opened Manage | Passed |
| Empty project and skill forms showed required-field validation | Passed |
| Manage profile, project, and skill create/update/delete succeeded, including delete confirmation | Passed |
| Browser refresh restored the signed-in Manage session and saved data | Passed |
| Invalid local-storage token was cleared and `/manage` redirected to login | Passed |
| Expired local-storage token was cleared and `/manage` redirected to login | Passed |
| Logout earlier in the session returned the public header to Login and Register | Passed |
| First Tab focused the skip link | Passed |
| Tab moved through form fields | Passed |
| Stopping the API showed loading indicators, then `The SkillSnap API is unavailable. Start SkillSnap.Api and refresh the page.` | Passed |
| After the API restart, `/portfolio` loaded Maya Chen again | Passed |

## Issues found and fixed

| Issue | Fix |
| --- | --- |
| Delete confirmation did not take focus, and Escape did not cancel it | Added `ConfirmDialog`, moved focus into the dialog, and cancel on Escape |
| Mobile Menu `aria-expanded` was not a true/false value | Set `aria-expanded` to `"true"` or `"false"` |
| Register validation used raw property names `DisplayName` and `ConfirmPassword` | Added display names `Display name` and `Confirm password` |
| Unused template weather forecast endpoint remained in the API | Removed `WeatherForecastController` and `WeatherForecast` |
| Unused scaffold NUnit test always passed | Removed `SkillSnap.Tests/UnitTest1.cs` |
| Unused Bootstrap JavaScript, source maps, and unused CSS files were published with the client | Kept `bootstrap.min.css` only |
| Unused client list methods and an unused profile refresh method remained after shared state | Removed `GetProjectsAsync`, `GetSkillsAsync`, and `ProfileCard.RefreshAsync` |
| Unused `coverlet.collector` test dependency | Removed the package reference |
| `SkillSnap.Api.http` still pointed at the HTTP API URL | Pointed the sample file at `https://localhost:7210` |

## Remaining notes

The featured portfolio still contains extra demonstration projects created during earlier administrator checks, including `Admin Managed` and `Tide Watch`. Those records load and display. `Tide Watch` currently stores an HTTP client image URL from an earlier local session; the client maps the `harbor-board.svg` file name to the local asset, so the card still shows an image.

Public cache duration remains 30 seconds. Client shared portfolio state also expires after 30 seconds unless a write forces a refresh.
