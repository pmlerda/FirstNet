using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using FirstNet.Application.UseCases.Authentication;
using FirstNet.Application.Ports;
using FirstNet.Api.Endpoints;
using FirstNet.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
var onRender = string.Equals(builder.Configuration["RENDER"], "true", StringComparison.OrdinalIgnoreCase);
if (onRender)
{
    var hostname = builder.Configuration["RENDER_EXTERNAL_HOSTNAME"];
    if (string.IsNullOrWhiteSpace(hostname)) throw new InvalidOperationException("Falta RENDER_EXTERNAL_HOSTNAME.");
    builder.Configuration["AllowedHosts"] = hostname + ";localhost;127.0.0.1";
}
var port = builder.Configuration["PORT"];
if (!string.IsNullOrWhiteSpace(port))
{
    if (!int.TryParse(port, out var portNumber) || portNumber is < 1 or > 65535)
        throw new InvalidOperationException("PORT debe ser un puerto válido.");
    builder.WebHost.UseUrls($"http://0.0.0.0:{portNumber}");
}
builder.Services.AddScoped<IAuthenticateUser, AuthenticateUser>();
builder.Services.AddFirstNetInfrastructure(builder.Configuration);

// Las claves viven en memoria: reiniciar la API cierra las sesiones de esta demo.
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "FirstNet.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("assistant", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.Identity?.Name ?? "anonymous", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 6, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.OnRejected = async (context, token) => await context.HttpContext.Response.WriteAsJsonAsync(
        new { message = "Esperá un momento antes de enviar otra consulta." }, cancellationToken: token);
});
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "FirstNet.Csrf";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});

var app = builder.Build();
await app.Services.InitializeFirstNetDatabaseAsync(app.Configuration, app.Environment.IsDevelopment());
if (onRender)
{
    // Render fuerza HTTPS en su entrada pública; el salto privado al contenedor usa HTTP.
    // No se confía en X-Forwarded-For ni en cabeceras enviadas por el visitante.
    app.Use((context, next) => { context.Request.Scheme = "https"; return next(context); });
}
else if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.Headers.CacheControl = "no-store";
    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapDeploymentEndpoints();
app.MapAuthEndpoints();
app.MapMessageEndpoints();
app.MapAssistantEndpoints();
app.MapCourseChatEndpoints();
app.Run();

// Permite probar la API real con WebApplicationFactory, sin proveedores externos.
public partial class Program { }
