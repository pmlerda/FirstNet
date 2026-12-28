using System.Security.Cryptography;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Ports;
using Microsoft.AspNetCore.DataProtection;
namespace FirstNet.Infrastructure.Security;

// El historial está en el proveedor; este adaptador solo protege su referencia.
public sealed class DataProtectedAssistantConversationTokens(IDataProtectionProvider protection, string scope, string assistant = "tpi")
    : IAssistantConversationTokens
{
    public string Protect(Guid userId, string continuationId) =>
        Protector(userId).Protect(continuationId, TimeSpan.FromHours(23));

    public string Unprotect(Guid userId, string token)
    {
        try { return Protector(userId).Unprotect(token); }
        catch (CryptographicException) { throw new AssistantConversationExpiredException(); }
        catch (FormatException) { throw new AssistantConversationExpiredException(); }
    }

    private ITimeLimitedDataProtector Protector(Guid userId) => protection
        .CreateProtector("FirstNet.Assistant.Conversation.v1", assistant, scope, userId.ToString("N"))
        .ToTimeLimitedDataProtector();
}
