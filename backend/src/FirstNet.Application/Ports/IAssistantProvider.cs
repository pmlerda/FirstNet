using FirstNet.Domain;
namespace FirstNet.Application.Ports;

public interface IAssistantProvider
{
    string Name { get; }
    bool SupportsHistory { get; }
    Task<AssistantReply> ReplyAsync(AssistantPrompt prompt, string? continuationId = null,
        CancellationToken cancellationToken = default);
}
