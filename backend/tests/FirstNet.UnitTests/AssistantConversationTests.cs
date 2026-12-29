using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Ports;
using FirstNet.Application.UseCases.Assistant;
using FirstNet.Infrastructure.Security;
using FirstNet.Infrastructure.Tpi.Statement;
using Microsoft.AspNetCore.DataProtection;
using Moq;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class AssistantConversationTests
{
    [Fact]
    public async Task Use_case_continues_with_provider_id_and_returns_an_opaque_reference()
    {
        var userId = Guid.NewGuid();
        var tokens = Tokens(new EphemeralDataProtectionProvider());
        var provider = new Mock<IAssistantProvider>(MockBehavior.Strict);
        provider.SetupGet(p => p.SupportsHistory).Returns(true);
        provider.SetupGet(p => p.Name).Returns("Gemini");
        provider.Setup(p => p.ReplyAsync(It.Is<AssistantPrompt>(q => q.Question == "Primera" && q.Instructions.Contains("intercambios anteriores")), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantReply("Una respuesta", "turn-1"));
        provider.Setup(p => p.ReplyAsync(It.Is<AssistantPrompt>(q => q.Question == "Segunda"), "turn-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantReply("Otra respuesta", "turn-2"));
        var ask = new AskTpiAssistant(provider.Object, new EmbeddedTpiStatementSource(), tokens);
        var first = await ask.ExecuteAsync(userId, "Primera");
        Assert.True(first.SupportsHistory);
        Assert.Equal("Gemini", first.Provider);
        Assert.Equal("turn-1", first.InteractionId);
        Assert.DoesNotContain("turn-1", first.ConversationToken!);
        var second = await ask.ExecuteAsync(userId, "Segunda", first.ConversationToken);
        Assert.Equal("Otra respuesta", second.Answer);
        Assert.Equal("Gemini", second.Provider);
        Assert.Equal("turn-2", second.InteractionId);
        Assert.Equal("turn-2", tokens.Unprotect(userId, second.ConversationToken!));
        provider.Verify(p => p.ReplyAsync(It.IsAny<AssistantPrompt>(), "turn-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Another_account_cannot_continue_a_conversation_or_call_the_model()
    {
        var tokens = Tokens(new EphemeralDataProtectionProvider());
        var token = tokens.Protect(Guid.NewGuid(), "private-turn");
        var provider = new Mock<IAssistantProvider>(MockBehavior.Strict);
        provider.SetupGet(p => p.SupportsHistory).Returns(true);
        provider.SetupGet(p => p.Name).Returns("Gemini");
        var ask = new AskTpiAssistant(provider.Object, new EmbeddedTpiStatementSource(), tokens);
        await Assert.ThrowsAsync<AssistantConversationExpiredException>(() => ask.ExecuteAsync(Guid.NewGuid(), "Hola", token));
        provider.Verify(p => p.ReplyAsync(It.IsAny<AssistantPrompt>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Reference_is_bound_to_account_model_and_server_keys()
    {
        var protection = new EphemeralDataProtectionProvider();
        var tokens = Tokens(protection);
        var owner = Guid.NewGuid();
        var token = tokens.Protect(owner, "provider-id");
        Assert.Equal("provider-id", tokens.Unprotect(owner, token));
        Assert.Throws<AssistantConversationExpiredException>(() => tokens.Unprotect(Guid.NewGuid(), token));
        Assert.Throws<AssistantConversationExpiredException>(() => new DataProtectedAssistantConversationTokens(protection, "Gemini/another-model").Unprotect(owner, token));
        Assert.Throws<AssistantConversationExpiredException>(() => Tokens(new EphemeralDataProtectionProvider()).Unprotect(owner, token));
        Assert.Throws<AssistantConversationExpiredException>(() => tokens.Unprotect(owner, "not-a-token"));
    }

    [Fact]
    public void Expired_reference_cannot_be_reused()
    {
        var protection = new EphemeralDataProtectionProvider();
        var owner = Guid.NewGuid();
        var expired = protection.CreateProtector("FirstNet.Assistant.Conversation.v1", "tpi", "Gemini/test-model", owner.ToString("N"))
            .ToTimeLimitedDataProtector().Protect("provider-id", DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.Throws<AssistantConversationExpiredException>(() => Tokens(protection).Unprotect(owner, expired));
    }

    [Fact]
    public async Task New_conversation_omits_continuation_and_stateless_provider_returns_no_token()
    {
        var provider = new Mock<IAssistantProvider>(MockBehavior.Strict);
        provider.SetupGet(p => p.SupportsHistory).Returns(false);
        provider.SetupGet(p => p.Name).Returns("Groq");
        provider.Setup(p => p.ReplyAsync(It.Is<AssistantPrompt>(q => q.Instructions.Contains("Cada pregunta es independiente")), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantReply("Respuesta"));
        var ask = new AskTpiAssistant(provider.Object, new EmbeddedTpiStatementSource(), Tokens(new EphemeralDataProtectionProvider()));
        var result = await ask.ExecuteAsync(Guid.NewGuid(), "Hola");
        Assert.False(result.SupportsHistory);
        Assert.Equal("Groq", result.Provider);
        Assert.Null(result.InteractionId);
        Assert.Null(result.ConversationToken);
        await Assert.ThrowsAsync<AssistantConversationExpiredException>(() => ask.ExecuteAsync(Guid.NewGuid(), "Hola", "old-token"));
        provider.Verify(p => p.ReplyAsync(It.IsAny<AssistantPrompt>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Empty_answer_is_not_a_completed_turn_and_never_protects_history(bool history)
    {
        var provider = new Mock<IAssistantProvider>(MockBehavior.Strict);
        provider.SetupGet(p => p.SupportsHistory).Returns(history);
        provider.Setup(p => p.ReplyAsync(It.IsAny<AssistantPrompt>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantReply("   ", history ? "turn-1" : null));
        var tokens = new Mock<IAssistantConversationTokens>(MockBehavior.Strict);
        var ask = new AskTpiAssistant(provider.Object, new EmbeddedTpiStatementSource(), tokens.Object);

        await Assert.ThrowsAsync<AssistantUnavailableException>(() => ask.ExecuteAsync(Guid.NewGuid(), "Pregunta"));
        tokens.VerifyNoOtherCalls();
    }

    private static IAssistantConversationTokens Tokens(IDataProtectionProvider protection) =>
        new DataProtectedAssistantConversationTokens(protection, "Gemini/test-model");
}
