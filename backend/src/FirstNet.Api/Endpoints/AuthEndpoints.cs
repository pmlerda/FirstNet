using FirstNet.Application.Common.Results;
using FirstNet.Application.Ports;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
namespace FirstNet.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
        app.MapGet("/api/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
            Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken }));

        var auth = app.MapGroup("/api/auth");
        // Los POST requieren un token antifalsificación, además de la cookie de sesión.
        auth.AddEndpointFilter(async (context, next) =>
        {
            if (HttpMethods.IsPost(context.HttpContext.Request.Method))
            {
                var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
                try { await antiforgery.ValidateRequestAsync(context.HttpContext); }
                catch (AntiforgeryValidationException)
                {
                    return Results.BadRequest(new { message = "La solicitud venció. Intentá nuevamente." });
                }
            }
            return await next(context);
        });

        auth.MapPost("/login", async (LoginRequest request, HttpContext context, IAuthenticateUser authenticate, CancellationToken cancellationToken) =>
        {
            var result = await authenticate.ExecuteAsync(request.Username, request.Password, cancellationToken);
            if (result.Status == AuthenticationStatus.InvalidInput)
                return Results.BadRequest(new { message = "Completá usuario y contraseña (máximo 100 y 200 caracteres)." });
            if (result.Status == AuthenticationStatus.InvalidCredentials)
                return Results.Json(new { message = "Usuario o contraseña incorrectos." }, statusCode: 401);

            var user = result.User!;
            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Username), new Claim(ClaimTypes.Role, user.Role) },
                CookieAuthenticationDefaults.AuthenticationScheme);
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = false });
            return Results.Ok(new { username = user.Username, role = user.Role });
        });

        auth.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
        {
            username = user.Identity!.Name,
            role = user.FindFirstValue(ClaimTypes.Role)
        })).RequireAuthorization();

        auth.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        }).RequireAuthorization();

    }
    private sealed record LoginRequest(string? Username, string? Password);
}
