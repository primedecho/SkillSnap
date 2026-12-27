using Microsoft.AspNetCore.Mvc.ApplicationModels;
using SkillSnap.Api.Controllers;

namespace SkillSnap.Api.Data;

/// <summary>
/// Removes development-only controllers from the application model outside Development.
/// </summary>
public sealed class DevelopmentOnlyControllerConvention : IApplicationModelConvention
{
    private readonly IHostEnvironment _environment;

    public DevelopmentOnlyControllerConvention(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public void Apply(ApplicationModel application)
    {
        if (_environment.IsDevelopment())
        {
            return;
        }

        foreach (Type controllerType in new[] { typeof(SeedController), typeof(DevAdminController) })
        {
            ControllerModel? controller = application.Controllers
                .FirstOrDefault(candidate => candidate.ControllerType == controllerType);

            if (controller is not null)
            {
                application.Controllers.Remove(controller);
            }
        }
    }
}
