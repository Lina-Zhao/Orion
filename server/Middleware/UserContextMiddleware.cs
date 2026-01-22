using server.Services;

namespace server.Middleware;

public class UserContextMiddleware
{
    private readonly RequestDelegate _next;

    public UserContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IUserContextService userContextService)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            try
            {
                await userContextService.GetOrCreateUserAsync(context.User);
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 500;
                await context.Response.WriteAsJsonAsync(new { error = "Failed to process user context", details = ex.Message });
                return;
            }
        }

        await _next(context);
    }
}
