using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Aisaka.WebCore.Attributes;

public class RequireRccRequestAttribute : ActionFilterAttribute, IAsyncActionFilter
{
    private static string? GetAccessKeyHeader(HttpRequest request)
    {
        return request.Headers.TryGetValue("accesskey", out var v) && v.Count > 0
            ? v[0]
            : null;
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!Aisaka.Configuration.IsAuthorizedGameOrRccRequest(GetAccessKeyHeader(context.HttpContext.Request)))
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.HttpContext.Response.WriteAsJsonAsync(new
            {
                errors = new List<dynamic>()
                {
                    new
                    {
                        message = "Unauthorized",
                        code = 0,
                    }
                }
            });
            return;
        }

        await next();
    }
}