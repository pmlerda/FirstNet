using FirstNet.Domain;
namespace FirstNet.Application.Ports;

public interface IStreamingAssistantProvider
{
    string Name { get; }
    IAsyncEnumerable<AssistantStreamEvent> ReplyStreamAsync(AssistantPrompt prompt,
        string? continuationId = null, CancellationToken cancellationToken = default);
}
