using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Nodi.Shared.Infrastructure.Swagger;

public class SwaggerDefaultValues : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation == null || context == null)
        {
            return;
        }

        var apiDescription = context.ApiDescription;
        
        operation.Deprecated |= apiDescription.IsDeprecated();
        
        if (operation.Parameters == null)
        {
            return;
        }
        
        foreach (var parameter in operation.Parameters)
        {
            var description = apiDescription.ParameterDescriptions.FirstOrDefault(p => p.Name == parameter.Name);

            if (description == null)
            {
                continue;
            }
            
            if (parameter.Description == null && description.ModelMetadata?.Description != null)
            {
                parameter.Description = description.ModelMetadata.Description;
            }
            
            if (parameter.Schema != null && parameter.Schema.Default == null && description.DefaultValue != null)
            {
                parameter.Schema.Default = new OpenApiString(description.DefaultValue.ToString());
            }
            
            parameter.Required |= description.IsRequired;
        }
    }
}