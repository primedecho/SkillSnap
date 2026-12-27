# Activity 2: Blazor Layout and Reusable Components

This stage adds the first SkillSnap client UI: reusable Blazor components, a portfolio page, and application navigation. The components render temporary fictional sample data. The frontend is not connected to the API yet.

## Component structure

| File | Role |
| --- | --- |
| `Components/ProfileCard.razor` | Shows one profile image, name, and biography |
| `Components/ProjectList.razor` | Loops over projects and renders a card for each item |
| `Components/SkillTags.razor` | Loops over skills and renders a tag for each item |
| `Pages/Portfolio.razor` | Portfolio page that composes all three components |
| `Pages/Home.razor` | Landing page with a link to the sample portfolio |
| `Data/SamplePortfolioData.cs` | In-memory fictional profile, projects, and skills |
| `Models/` | Client display models used by the components |
| `Layout/NavMenu.razor` | Home and Portfolio navigation |

Each component has a matching `.razor.css` file. Those styles stay scoped to the component, which keeps the layout maintainable as more pages are added.

## Parameters

Component parameters pass data from a parent to a child. The portfolio page owns the sample data and supplies it to the reusable components.

`ProfileCard` receives three required values:

```razor
<ProfileCard Name="@Profile.Name"
             Bio="@Profile.Bio"
             ProfileImageUrl="@Profile.ProfileImageUrl" />
```

```csharp
[Parameter, EditorRequired]
public string Name { get; set; } = string.Empty;
```

`ProjectList` and `SkillTags` receive collections:

```razor
<SkillTags Skills="@Profile.Skills" />
<ProjectList Projects="@Profile.Projects" />
```

```csharp
[Parameter]
public IReadOnlyList<PortfolioProject> Projects { get; set; } = [];
```

Because the components receive data through parameters, the same card, list, and tags can later render API results without changing their markup.

## Razor rendering

`ProjectList` and `SkillTags` use Razor `@foreach` loops. The parent does not repeat card or tag markup. If a project title, image, skill name, or proficiency level changes in the source list, the rendered UI follows that data.

```razor
@foreach (PortfolioProject project in Projects)
{
    <article class="project-card">
        <img src="@project.ImageUrl" alt="@($"{project.Title} preview")" />
        <h3>@project.Title</h3>
        <p>@project.Description</p>
    </article>
}
```

Empty collections show a short empty-state message instead of a blank section.

## Sample data

`SamplePortfolioData.FeaturedProfile` is a fictional Maya Chen portfolio. It includes a local profile illustration, three project previews, and four skills with proficiency levels. Images are stored under `wwwroot/images` so the page can render without network calls.

This data lives only in the client for the current stage.

## Layout and navigation

`MainLayout` keeps the responsive sidebar used by the Blazor template:

- On narrow screens the navigation collapses behind a menu button
- On wider screens the sidebar stays visible beside the page content

`NavMenu` now links to Home (`/`) and Portfolio (`/portfolio`). The sample Counter and Weather pages were removed so the navigation matches the portfolio application.

The portfolio page stacks the profile card, skill tags, and project list. Project cards use one column on small screens, two columns from 720px, and three columns from 1100px. Skill tags wrap onto additional rows when needed.

## Run the client

```powershell
dotnet run --project SkillSnap.Client --launch-profile http
```

Open [http://localhost:5211/portfolio](http://localhost:5211/portfolio).
