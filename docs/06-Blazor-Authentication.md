# Activity 3: Blazor Authentication

This stage adds client-side registration, login, logout, and a persistent user session to SkillSnap.Client. The browser stores a short-lived JWT in local storage so a refresh can restore a valid session. Passwords and refresh tokens are not stored. The API remains the authority for every write.

## Client services

| File | Responsibility |
| --- | --- |
| `AuthService.cs` | Register, login, logout, and session completion |
| `UserSessionService.cs` | Read, write, and clear the local session |
| `CustomAuthenticationStateProvider.cs` | Publish authentication state and change notifications |
| `ApiAuthorizationHandler.cs` | Attach a bearer token only to SkillSnap API origins |

`Login.razor` and `Register.razor` collect credentials with `EditForm` validation. Successful authentication stores the access token, expiration, email, roles, and portfolio id. The password fields are cleared after submit.

## Session persistence

The course flow stores the access token in browser local storage under `skillsnap.auth.session`. On startup, `CustomAuthenticationStateProvider` restores that session if the token is present, well-formed, and unexpired.

The client clears authentication data when:

- the user logs out
- the stored token is missing, malformed, or expired
- the API rejects a protected request with `401 Unauthorized`

Short-lived access tokens are used. This educational app does not issue or persist refresh tokens.

## Authorization-aware UI

`AuthorizeView` shows Login and Register to anonymous visitors, and Manage plus Logout to signed-in users. `/manage` uses `[Authorize]` and `AuthorizeRouteView` redirects anonymous visitors to `/login`.

The public `/portfolio` page stays readable without an account. Add forms appear only on the protected manage page.

Client-side role checks and hidden buttons are not security controls. A user can edit the browser UI or local storage. SkillSnap.Api still validates the JWT, role, and portfolio ownership on every sensitive operation.

## Token attachment

`ApiAuthorizationHandler` adds `Authorization: Bearer` only when the request targets the configured `ApiBaseUrl` or `ApiBaseUrlHttps` origin. Tokens are not attached to requests for any other host.

## Local storage limitations

Local storage is readable by any script on the same origin. A cross-site scripting bug could steal the access token. Local storage is acceptable for this classroom demonstration and is not a production session design.

A production SkillSnap deployment should use a backend-for-frontend or OpenID Connect provider, store tokens in Secure HttpOnly cookies, rotate refresh tokens on the server, and keep authorization decisions on the API.

## Run the applications

Start the API with the HTTPS profile, then start the client with the HTTPS profile:

```powershell
dotnet run --project SkillSnap.Api --launch-profile https
dotnet run --project SkillSnap.Client --launch-profile https
```

Open [https://localhost:7211/register](https://localhost:7211/register) or [https://localhost:7211/login](https://localhost:7211/login). After signing in, manage the portfolio at [https://localhost:7211/manage](https://localhost:7211/manage). Refresh the page to confirm the session is restored. Log out to clear local storage.

Passwords must be at least 8 characters and include uppercase, lowercase, a digit, and a non-alphanumeric character. Example: `Portfolio1!`.

## Verification

The client flow was checked for:

- registration and login
- validation and invalid-credential errors
- session restoration after refresh
- logout clearing local storage
- anonymous access to `/manage` redirecting to login
- expired or malformed stored tokens being discarded
