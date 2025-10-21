using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Versioning;

namespace Nodi.Shared.Infrastructure.Versioning;

public class NodiVersioningErrorProvider : DefaultErrorResponseProvider
{
    public override IActionResult CreateResponse(ErrorResponseContext context)
    {
        if (context.ErrorCode is "UnsupportedApiVersion" or "InvalidApiVersion")
        {
            throw new UnsupportedApiVersionException();
        }

        return base.CreateResponse(context);
    }
}