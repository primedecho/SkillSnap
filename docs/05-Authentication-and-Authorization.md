# Activity 3: Authentication and Authorization

This stage adds ASP.NET Core Identity, locally issued JWTs, and portfolio ownership checks to SkillSnap.Api. Public portfolio reads stay anonymous. Operations that change portfolio content require a valid token. Locally issued JWTs are an educational authentication implementation, not a production identity provider.

## Identity and the database

`ApplicationUser` inherits from `IdentityUser`. `SkillSnapContext` now inherits from `IdentityDbContext<ApplicationUser>` and still maps `PortfolioUser`, `Project`, and `Skill`.

The `AddIdentity` migration creates the Identity tables and links accounts to portfolios:

| Column | Purpose |
| --- | --- |
| `AspNetUsers.PortfolioUserId` | One-to-one link from the account to its portfolio |
| `PortfolioUsers.ApplicationUserId` | Reverse link used by ownership checks |

Each successful registration creates a `PortfolioUser` profile and assigns the `User` role. Seeded sample profiles such as Maya Chen remain public read-only records until an administrator manages them.

Apply the migration with:

```powershell
dotnet tool restore
dotnet ef database update --project SkillSnap.Api --startup-project SkillSnap.Api
```

The API also applies pending migrations on startup.

## Authentication endpoints

| Method | Path | Access | Result |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Anonymous | `201` with a JWT, roles, and portfolio id |
| `POST` | `/api/auth/login` | Anonymous | `200` with a JWT, or `401` for invalid credentials |

`AuthController` uses `UserManager<ApplicationUser>` to create accounts and hash passwords with Identity's established password hasher. Login uses `SignInManager<ApplicationUser>.CheckPasswordSignInAsync` with lockout enabled.

Registration validates email, display name, and password. Passwords must be at least 8 characters and include uppercase, lowercase, a digit, and a non-alphanumeric character. Duplicate emails return `409`. Failed logins return a generic invalid-credentials response. After five failed attempts the account is locked for five minutes.

## JWT validation

Tokens are signed with HMAC-SHA256. Validation requires:

- a valid signature
- the configured issuer (`SkillSnap`)
- the configured audience (`SkillSnap.Client`)
- a valid lifetime
- role claims on the token

The default token lifetime is 60 minutes. HTTPS redirection is enabled. Outside Development, JWT bearer metadata also requires HTTPS.

## Secrets

The signing key is not stored in source control. Set it with User Secrets or the `Jwt__Key` environment variable:

```powershell
dotnet user-secrets init --project SkillSnap.Api
dotnet user-secrets set "Jwt:Key" "<at-least-32-character-secret>" --project SkillSnap.Api
dotnet user-secrets set "AdminBootstrap:Key" "<development-bootstrap-key>" --project SkillSnap.Api
```

The API refuses to start if `Jwt:Key` is missing or shorter than 32 characters. `appsettings.json` stores only the issuer, audience, and expiration.

## Roles and administrator provisioning

SkillSnap creates two roles at startup: `User` and `Admin`. New registrations receive `User` automatically.

Administrators are provisioned only in Development through `POST /api/auth/bootstrap-admin`. The request must include the `X-SkillSnap-Admin-Bootstrap` header whose value matches `AdminBootstrap:Key` from User Secrets or environment variables. Outside Development the endpoint is removed from the application model.

## Authorization and ownership

| Operation | Anonymous | User | Admin |
| --- | --- | --- | --- |
| `GET /api/projects`, `/api/skills`, `/api/profiles/{id}` | Yes | Yes | Yes |
| Create, update, or delete own projects and skills | No | Yes | Yes |
| Update own profile | No | Yes | Yes |
| Modify another portfolio | No | No | Yes |
| `POST /api/seed` | No | No | Yes, Development only |

Write endpoints use `[Authorize]`. Ordinary users can change only the portfolio linked to their account. A submitted `PortfolioUserId` is not treated as proof of ownership. If a non-admin submits another profile id, the API returns `403 Forbidden`. Administrators may target an existing portfolio id when managing content.

## Swagger

Development OpenAPI documents include a Bearer security scheme. In Swagger UI, use **Authorize** and paste a JWT from register, login, or administrator bootstrap.

Swagger UI: [http://localhost:5210/swagger](http://localhost:5210/swagger)

## Example requests

```powershell
dotnet user-secrets set "Jwt:Key" "<at-least-32-character-secret>" --project SkillSnap.Api
dotnet run --project SkillSnap.Api --launch-profile https
```

Register and call a protected endpoint:

```powershell
$auth = Invoke-RestMethod -Method Post -Uri https://localhost:7210/api/auth/register -ContentType "application/json" -Body '{"email":"nora@example.com","password":"Portfolio1!","displayName":"Nora Blake"}'
Invoke-RestMethod -Method Post -Uri https://localhost:7210/api/projects -Headers @{ Authorization = "Bearer $($auth.token)" } -ContentType "application/json" -Body (@{ title = "Northwind Atlas"; description = "A documentation site that turns API notes into searchable guides."; imageUrl = "https://example.com/images/northwind-atlas.png"; portfolioUserId = $auth.portfolioUserId } | ConvertTo-Json)
```

Public reads still work without a token:

```powershell
Invoke-RestMethod -Uri https://localhost:7210/api/profiles/1
```

## Tests

```powershell
dotnet test SkillSnap.sln
```

Automated tests cover registration, login, invalid credentials, lockout, token validation, roles, ownership, administrator access, and anonymous public reads.
