using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.UseCases.Assistant;
using Microsoft.AspNetCore.Antiforgery;
namespace FirstNet.Api.Endpoints;

public static class AssistantEndpoints
{
    public static void MapAssistantEndpoints(this WebApplication app)
    {
        app.MapPost("/api/assistant/tpi/ask", async (AssistantRequest request, HttpContext context,
            IAntiforgery antiforgery, AskTpiAssistant ask, CancellationToken cancellationToken) =>
        {
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException)
            { return Results.BadRequest(new { message = "La solicitud venció. Intentá nuevamente." }); }
            try { return Results.Ok(new { answer = await ask.ExecuteAsync(request.Question, cancellationToken) }); }
            catch (ArgumentException error) { return Results.BadRequest(new { message = error.Message }); }
            catch (AssistantUnavailableException error) { return Results.Json(new { message = error.Message }, statusCode: 503); }
        }).RequireAuthorization().RequireRateLimiting("assistant");
    }
    private sealed record AssistantRequest(string? Question);
}
