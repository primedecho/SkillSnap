# Activity 2: Full-Stack Integration

This stage connects SkillSnap.Client to SkillSnap.Api. The portfolio page no longer uses hardcoded sample data. Profile, project, and skill components load API responses, and the add forms persist new records in SQLite.

## Client services

| Service | Methods | API routes |
| --- | --- | --- |
| `ProfileService` | `GetProfileAsync` | `GET /api/profiles/{id}` |
| `ProjectService` | `GetProjectsAsync`, `AddProjectAsync` | `GET` and `POST /api/projects` |
| `SkillService` | `GetSkillsAsync`, `AddSkillAsync` | `GET` and `POST /api/skills` |

`SkillSnapApiClient` sends the HTTP requests, deserializes JSON, and converts failures into a readable `ApiResult`. The three portfolio services stay thin and only choose the route and payload type.

## HttpClient configuration

`Program.cs` registers a named `HttpClient` called `SkillSnapApi`. The base URL comes from client configuration:

```json
{
  "ApiBaseUrl": "http://localhost:5210",
  "ApiBaseUrlHttps": "https://localhost:7210",
  "FeaturedProfileId": 1
}
```

When the Blazor app is served over HTTP, it uses `ApiBaseUrl`. When it is served over HTTPS, it uses `ApiBaseUrlHttps`. The services receive `IHttpClientFactory` through dependency injection.

CORS on the API already allows the client origins `http://localhost:5211` and `https://localhost:7211`.

## Component integration

`ProfileCard`, `ProjectList`, and `SkillTags` use `@inject` and asynchronous lifecycle methods.

| Component | Load behavior |
| --- | --- |
| `ProfileCard` | Calls `GetProfileAsync` for the featured profile id |
| `ProjectList` | Calls `GetProjectsAsync` and shows projects for that profile |
| `SkillTags` | Calls `GetSkillsAsync` and shows skills for that profile |

The portfolio page composes the three components and passes `FeaturedProfileId`.

## Forms, state, and errors

`ProjectList` and `SkillTags` include `EditForm` components with `DataAnnotationsValidator`. Client validation covers required fields, text lengths, skill levels, and absolute `http`/`https` image URLs.

Each component handles:

- loading text while a request is in flight
- empty states when the API returns no matching records
- error messages when the API is unavailable, times out, or returns an invalid payload
- form-level feedback when a create request fails
- a refresh of the list or tags after a successful create

If SkillSnap.Api is not running, the page stays usable and shows a message asking the user to start the API.

## Run both applications

In one terminal:

```powershell
dotnet run --project SkillSnap.Api --launch-profile http
Invoke-RestMethod -Method Post -Uri http://localhost:5210/api/seed
```

In a second terminal:

```powershell
dotnet run --project SkillSnap.Client --launch-profile http
```

Open [http://localhost:5211/portfolio](http://localhost:5211/portfolio). Add a project or skill, confirm it appears in the page, then check SQLite or `GET /api/projects` and `GET /api/skills` to confirm the record persisted.
