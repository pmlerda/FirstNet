using FirstNet.Application.UseCases.Messaging;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Domain;
using Microsoft.AspNetCore.Antiforgery;
namespace FirstNet.Api.Endpoints;

public static class MessageEndpoints
{
    public static void MapMessageEndpoints(this WebApplication app)
    {
        var messages = app.MapGroup("/api/messages").RequireAuthorization();
        messages.MapGet("/received", (HttpContext context, GetReceivedMessages getReceivedMessages) =>
            Results.Ok(getReceivedMessages.Execute(context.User.Identity!.Name!)));
        messages.MapGet("/sent", (HttpContext context, GetSentMessages getSentMessages) =>
            Results.Ok(getSentMessages.Execute(context.User.Identity!.Name!)));
        messages.MapPost("/", async (MessageRequest request, HttpContext context, IAntiforgery antiforgery,
            PublishMessage publish, CancellationToken cancellationToken) =>
        {
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException)
            { return Results.BadRequest(new { message = "La solicitud venció. Intentá nuevamente." }); }
            try
            {
                var message = await publish.ExecuteAsync(request.Text, context.User.Identity!.Name!, cancellationToken);
                return Results.Accepted(value: message);
            }
            catch (ArgumentException error) { return Results.BadRequest(new { message = error.Message }); }
            catch (MessagingUnavailableException error) { return Results.Json(new { message = error.Message }, statusCode: 503); }
        });
    }
    private sealed record MessageRequest(string? Text);
}
