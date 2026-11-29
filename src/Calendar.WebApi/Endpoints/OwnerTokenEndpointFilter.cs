namespace Calendar.WebApi.Endpoints;

// Protects owner endpoints with a pre-shared Bearer token from configuration.
// When the token is not configured, protection is disabled entirely (ADR-0003).
public sealed class OwnerTokenEndpointFilter : IEndpointFilter
{
    public const string ConfigurationKey = "Owner:Token";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var token = configuration[ConfigurationKey];
        if (string.IsNullOrEmpty(token))
        {
            return await next(context);
        }

        var authorization = context.HttpContext.Request.Headers.Authorization.ToString();
        if (authorization == $"Bearer {token}")
        {
            return await next(context);
        }

        return Results.Problem(
            detail: "Missing or invalid owner token.",
            statusCode: StatusCodes.Status401Unauthorized);
    }
}

public static class OwnerAuthorizationExtensions
{
    public static RouteHandlerBuilder RequireOwnerToken(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter<OwnerTokenEndpointFilter>();
}
