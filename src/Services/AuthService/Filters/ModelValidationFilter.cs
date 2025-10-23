using AuthService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AuthService.Filters;

public class ModelValidationFilter : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var validationErrors = context.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .SelectMany(x => x.Value!.Errors.Select(e => new ValidationErrorResponse
                {
                    Field = x.Key,
                    Message = e.ErrorMessage,
                    AttemptedValue = x.Value.AttemptedValue
                }))
                .ToList();

            var errorResponse = new DetailedErrorResponse
            {
                Success = false,
                Message = "Validation failed",
                ValidationErrors = validationErrors,
                TraceId = context.HttpContext.TraceIdentifier
            };

            context.Result = new BadRequestObjectResult(errorResponse);
        }

        base.OnActionExecuting(context);
    }
}