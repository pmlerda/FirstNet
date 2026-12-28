using System.Security.Claims;
using System.Text.Json;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Common.Results;
using FirstNet.Application.UseCases.Assistant;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
namespace FirstNet.Api.Endpoints;

public static class CourseChatEndpoints
{
    public static void MapCourseChatEndpoints(this WebApplication app) => app
        .MapPost("/api/assistant/course/stream", HandleAsync)
        .RequireAuthorization().RequireRateLimiting("assistant");

    private static async Task HandleAsync(CourseChatRequest request, HttpContext context,
        IAntiforgery antiforgery, AskCourseAssistant ask, ILoggerFactory logs, CancellationToken ct)
    {
        try { await antiforgery.ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException)
        { await ErrorAsync(context, 400, "La solicitud venció. Intentá nuevamente.", ct); return; }
        if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        { context.Response.StatusCode = 401; return; }
        try
        {
            await foreach (var item in ask.ExecuteAsync(userId, request.Question, request.ConversationToken, ct))
            {
                if (!context.Response.HasStarted)
                {
                    context.Response.ContentType = "text/event-stream";
                    context.Response.Headers.CacheControl = "no-store, no-transform";
                    context.Response.Headers["X-Accel-Buffering"] = "no";
                    context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
                }
                switch (item)
                {
                    case CourseChatText text:
                        await SendAsync(context, "delta", new { text = text.Text }, ct);
                        break;
                    case CourseChatCompleted completed:
                        await SendAsync(context, "completed", completed, ct);
                        break;
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (IOException) when (ct.IsCancellationRequested) { }
        catch (ArgumentException error) { await ErrorAsync(context, 400, error.Message, ct); }
        catch (AssistantConversationExpiredException error) { await ErrorAsync(context, 409, error.Message, ct); }
        catch (AssistantUnavailableException error) { await ErrorAsync(context, 503, error.Message, ct); }
        catch (Exception)
        {
            logs.CreateLogger("CourseChat").LogError("No se pudo completar el flujo de Chat de la cátedra.");
            await ErrorAsync(context, 500, "No se pudo completar la respuesta. Intentá nuevamente.", ct);
        }
    }

    private static async Task ErrorAsync(HttpContext context, int status, string message, CancellationToken ct)
    {
        if (ct.IsCancellationRequested) return;
        if (context.Response.HasStarted)
            await SendAsync(context, "error", new { message, status }, ct);
        else
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new { message }, cancellationToken: ct);
        }
    }

    private static async Task SendAsync(HttpContext context, string kind, object data, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(data, data.GetType(), JsonSerializerOptions.Web);
        await context.Response.WriteAsync($"event: {kind}\ndata: {json}\n\n", ct);
        await context.Response.Body.FlushAsync(ct);
    }

    private sealed record CourseChatRequest(string? Question, string? ConversationToken);
}
