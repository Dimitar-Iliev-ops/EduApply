using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace EduApply.Identity.API.Security;
public sealed class CsrfValidationFilter(IAntiforgery antiforgery) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!HttpMethods.IsGet(context.HttpContext.Request.Method) && !await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            context.Result = new ObjectResult(new ProblemDetails { Status = 400, Title = "The CSRF token is missing or invalid.",
                Extensions = { ["code"] = "invalid_csrf" } }) { StatusCode = 400 };
            return;
        }
        await next();
    }
}
