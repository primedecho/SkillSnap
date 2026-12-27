# Activity 1: Data Models and Database Foundation

This stage adds the SkillSnap data model, SQLite persistence, the `InitialCreate` migration, and a development-only seed endpoint. Portfolio CRUD controllers and client integration are not part of this stage.

Generated database files such as `SkillSnap.Api/App_Data/skillsnap.db` are local artifacts. They are excluded from version control.

## Models

The API models live in `SkillSnap.Api/Models`.

### PortfolioUser

| Property | Type | Rules |
| --- | --- | --- |
| `Id` | `int` | Primary key, identity, must be greater than 0 |
| `Name` | `string` | Required, 2–100 characters, unique |
| `Bio` | `string` | Required, 10–1000 characters |
| `ProfileImageUrl` | `string` | Required URL, up to 500 characters |
| `Projects` | collection | One-to-many children |
| `Skills` | collection | One-to-many children |

### Project

| Property | Type | Rules |
| --- | --- | --- |
| `Id` | `int` | Primary key, identity, must be greater than 0 |
| `Title` | `string` | Required, 2–150 characters |
| `Description` | `string` | Required, 10–2000 characters |
| `ImageUrl` | `string` | Required URL, up to 500 characters |
| `PortfolioUserId` | `int` | Required foreign key to `PortfolioUsers.Id` |

Each user can own many projects. Project titles are unique per user.

### Skill

| Property | Type | Rules |
| --- | --- | --- |
| `Id` | `int` | Primary key, identity, must be greater than 0 |
| `Name` | `string` | Required, 1–80 characters |
| `Level` | `string` | Required. One of `Beginner`, `Intermediate`, `Advanced`, `Expert` |
| `PortfolioUserId` | `int` | Required foreign key to `PortfolioUsers.Id` |

Each user can own many skills. Skill names are unique per user.

Validation uses data annotations on the models and Fluent API configuration in `SkillSnapContext`. SQLite check constraints enforce the same key, foreign-key, and skill-level rules in the database.

## Relationships

```text
PortfolioUsers 1 ──── * Projects
PortfolioUsers 1 ──── * Skills
```

`Project.PortfolioUserId` and `Skill.PortfolioUserId` are required foreign keys. Deleting a portfolio user cascades to that user's projects and skills.

## EF Core and SQLite

`SkillSnap.Api/Data/SkillSnapContext.cs` is the EF Core session with the database. It exposes three sets:

| `DbSet` | Entity | Table |
| --- | --- | --- |
| `PortfolioUsers` | `PortfolioUser` | `PortfolioUsers` |
| `Projects` | `Project` | `Projects` |
| `Skills` | `Skill` | `Skills` |

The API registers the context with dependency injection:

```csharp
builder.Services.AddDbContext<SkillSnapContext>(options =>
    options.UseSqlite(connectionString));
```

The SQLite connection string is configured in `appsettings.json`:

```text
Data Source=App_Data/skillsnap.db
```

On startup the API applies pending migrations. Seeding is not automatic; it runs only when the development seed endpoint is called.

## Migrations

The initial schema is stored in `SkillSnap.Api/Data/Migrations` as `InitialCreate`.

Apply migrations with:

```powershell
dotnet tool restore
dotnet ef database update --project SkillSnap.Api --startup-project SkillSnap.Api
```

## Seeding

`POST /api/seed` inserts fictional sample profiles, projects, and skills. The seeder matches existing users by name and existing projects or skills by title or name, so a second call does not duplicate rows.

The endpoint is registered only in the Development environment. Outside Development, `SeedController` is removed from the application model, so `/api/seed` is not a public production operation. OpenAPI and Swagger UI remain Development-only as well.

Sample profiles:

| Name | Role | Projects | Skills |
| --- | --- | --- | --- |
| Maya Chen | Full-stack engineer | Harbor Board, Lumen Notes | C#, Blazor, SQLite |
| Luis Ortega | Product designer | Atlas Maps | Figma, Accessibility, CSS |
| Aisha Rahman | Cloud architect | Pulse Relay, Courier Queue | Azure, REST APIs, C# |

Seed from a local Development run:

```powershell
dotnet run --project SkillSnap.Api --launch-profile http
Invoke-RestMethod -Method Post -Uri http://localhost:5210/api/seed
```

Swagger UI: [http://localhost:5210/swagger](http://localhost:5210/swagger)

## Tests

Automated tests do not use `App_Data/skillsnap.db`. Each persistence test creates a unique SQLite file under the temporary directory, applies `InitialCreate`, and deletes the file afterwards.

Those tests verify that:

- the schema contains the three tables and the expected foreign keys
- seeding persists profiles, projects, and skills with the correct relationships
- seeding is idempotent
- deleting a user cascades to that user's projects and skills

```powershell
dotnet test SkillSnap.sln
```
