# Activity 4: Portfolio CRUD Functionality

This stage completes project and skill management for SkillSnap. Public reads stay anonymous. Every create, update, and delete still requires a valid JWT, and the API decides ownership from the authenticated account.

## Endpoints

| Method | Path | Access | Success |
| --- | --- | --- | --- |
| `GET` | `/api/projects` | Anonymous | `200` |
| `GET` | `/api/projects/{id}` | Anonymous | `200` |
| `POST` | `/api/projects` | Authenticated | `201` |
| `PUT` | `/api/projects/{id}` | Authenticated owner or admin | `200` |
| `DELETE` | `/api/projects/{id}` | Authenticated owner or admin | `204` |
| `GET` | `/api/skills` | Anonymous | `200` |
| `GET` | `/api/skills/{id}` | Anonymous | `200` |
| `POST` | `/api/skills` | Authenticated | `201` |
| `PUT` | `/api/skills/{id}` | Authenticated owner or admin | `200` |
| `DELETE` | `/api/skills/{id}` | Authenticated owner or admin | `204` |
| `GET` | `/api/profiles/{id}` | Anonymous | `200` |
| `PUT` | `/api/profiles/{id}` | Authenticated owner or admin | `200` |

Missing resources return `404`. Invalid ids return `400`. Duplicate titles or skill names return `409`. Validation failures return `400`.

## Ownership

Create requests may include a `PortfolioUserId`, but that value is not proof of ownership. `PortfolioAccessService` loads the signed-in `ApplicationUser` from the JWT and compares it with the portfolio linked to that account.

Update and delete load the target project, skill, or profile by id, then check whether the authenticated user owns that resource. Changing a route id to another user's project, skill, or profile returns `403 Forbidden`. Administrators may manage another portfolio. Ordinary users cannot.

Client-side buttons and hidden forms are only a convenience. SkillSnap.Api still authorizes every modification.

## Blazor management interface

`/manage` is protected with `[Authorize]`. After sign-in, the page uses the session portfolio id and calls:

- `ProfileService.UpdateProfileAsync`
- `ProjectService.GetProjectAsync`, `AddProjectAsync`, `UpdateProjectAsync`, and `DeleteProjectAsync`
- `SkillService.GetSkillAsync`, `AddSkillAsync`, `UpdateSkillAsync`, and `DeleteSkillAsync`

The manage page supports:

- add, edit, and delete projects
- add, edit, and delete skills
- update biography and profile image

Forms use `EditForm` and DataAnnotations validation. Delete actions open a confirmation dialog before the API call. After a successful save, the relevant list or profile card reloads and shows a success or error message.

The public `/portfolio` page remains read-only.

## Run and test

```powershell
dotnet run --project SkillSnap.Api --launch-profile https
dotnet run --project SkillSnap.Client --launch-profile https
```

Swagger UI: [https://localhost:7210/swagger](https://localhost:7210/swagger)

1. Register or log in and copy the JWT.
2. Use **Authorize** in Swagger.
3. Create a project and skill, then `GET`, `PUT`, and `DELETE` them by id.
4. Update the profile with `PUT /api/profiles/{id}`.
5. Sign in as a second ordinary user and repeat `PUT` or `DELETE` against the first user's resource ids. The API returns `403`.

Then open [https://localhost:7211/manage](https://localhost:7211/manage) and repeat the same add, edit, delete, and profile updates in the Blazor interface.

## Tests

```powershell
dotnet test SkillSnap.sln
```

Automated tests cover GET by id, the complete CRUD workflow, profile updates, and attempts by an ordinary user to modify another portfolio by changing request identifiers.
