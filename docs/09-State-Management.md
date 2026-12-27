# Activity 4: Blazor State Management

This stage extends SkillSnap.Client so pages and components share one authenticated session and one in-memory copy of portfolio data. SkillSnap.Api and SQLite remain the durable source of truth. The browser cache is only a short-lived convenience.

## Shared state

`UserSessionService` now keeps:

| State | Source | Lifetime |
| --- | --- | --- |
| Authenticated user id | JWT `sub` / name identifier | Session, restored from local storage |
| Portfolio profile id | JWT `portfolio_user_id` | Session, restored from local storage |
| Roles | Login response and JWT role claims | Session, restored from local storage |
| Selected project | Current UI selection | Memory only |
| Editing and delete confirmation state | Manage page drafts | Memory only |

`PortfolioStateService` keeps the latest profile DTO for each loaded portfolio id, including nested projects and skills. Components read that shared DTO instead of issuing separate profile, project, and skill list requests.

Editing drafts, selected projects, and cached portfolio DTOs are not written to local storage. Local storage still holds only the short-lived access token session.

## Dependency injection lifetimes

| Service | Lifetime | Reason |
| --- | --- | --- |
| `UserSessionService` | Singleton | The HTTP authorization handler and every page must see the same session |
| `CustomAuthenticationStateProvider` | Singleton | Authentication state follows the shared session |
| `SkillSnapApiClient`, `ProfileService`, `ProjectService`, `SkillService` | Singleton | Shared state services can call the API without scoped-in-singleton conflicts |
| `PortfolioStateService` | Singleton | ProfileCard, SkillTags, ProjectList, and Manage share one cache |
| `ApiRequestCounter` | Singleton | Counts client API calls for the current app session |
| `AuthService` | Scoped | Completes login and logout against the shared session and cache |
| `ApiAuthorizationHandler` | Transient | Created by `IHttpClientFactory` for each handler pipeline |

## Notifications and reuse

`UserSessionService.SessionChanged` and `UserSessionService.StateChanged` notify authentication and editing listeners. `PortfolioStateService.StateChanged` notifies components when shared portfolio data is loaded, replaced, or cleared.

The first component that needs a portfolio loads `GET /api/profiles/{id}`. Concurrent callers wait on the same in-flight request. Later callers reuse the cached DTO for 30 seconds unless a successful create, update, or delete forces a refresh.

Successful writes still go to the API:

- Profile updates store the API response in the shared cache
- Project and skill writes refresh `GET /api/profiles/{id}` so every component sees the saved SQLite data

## Private state

Editing forms, drafts, and delete confirmations are bound to the current user id and portfolio profile id. If those identifiers do not match the signed-in account, SkillSnap clears the editing state instead of showing another user's draft.

Logout, a rejected or expired session, and login as a different account clear:

- the stored JWT session
- selected project and editing state
- the in-memory portfolio cache

A browser refresh restores a valid JWT from local storage and reloads portfolio data from the API. In-memory editing state is discarded on refresh.

## Request measurements

These counts come from browser resource timing on the HTTPS client talking to `https://localhost:7210`.

| Flow | Before | After |
| --- | --- | --- |
| First visit to `/portfolio` | 3 (`/api/profiles/1`, `/api/skills`, `/api/projects`) | 1 (`/api/profiles/1`) |
| Leave `/portfolio` and return within 30 seconds | 3 more requests | 0 additional requests |
| Open `/manage` | 4 (`/api/profiles/{id}` twice, `/api/skills`, `/api/projects`) | 1 (`/api/profiles/{id}`) |

After a successful skill or project write, the client still calls the write endpoint and then refreshes the owning profile so the shared cache matches the API.

## Verification

The client was checked for:

- navigation between Home, Portfolio, and Manage
- restored authentication after refresh
- restored project editing state when leaving and returning to Manage
- profile, skill, and project updates appearing after save
- browser refresh reloading API data and dropping in-memory edit forms
- logout clearing local storage and redirecting `/manage` to login
- login as a second account showing only that account's portfolio, with the previous edit form gone
