using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;

namespace Nodi.Shared.Abstractions.Kernel.Types;

[RequiredScope(RequiredScopesConfigurationKey = "AzureAdB2C:Scopes")]
[ApiController]
[Route("[controller]")]
public abstract class BaseController : ControllerBase
{
    protected ActionResult<T> OkOrNotFound<T>(T model)
    {
        if (model is not null)
        {
            return Ok(model);
        }

        return NotFound();
    }
}