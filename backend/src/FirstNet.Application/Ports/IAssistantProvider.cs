using FirstNet.Domain;
namespace FirstNet.Application.Ports;

public interface IAssistantProvider
{
    Task<string> ReplyAsync(AssistantPrompt prompt, CancellationToken cancellationToken = default);
}
