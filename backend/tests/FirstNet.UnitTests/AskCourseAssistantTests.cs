using System.Runtime.CompilerServices;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Common.Results;
using FirstNet.Application.Ports;
using FirstNet.Application.UseCases.Assistant;
using FirstNet.Infrastructure.Security;
using FirstNet.Infrastructure.Tpi.Statement;
using Microsoft.AspNetCore.DataProtection;
using Moq;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class AskCourseAssistantTests
{
    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("  ")]
    public async Task Invalid_input_does_not_contact_the_provider(string? question)
    {
        var provider = new Mock<IStreamingAssistantProvider>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentException>(() => Collect(new AskCourseAssistant(provider.Object, new EmbeddedTpiStatementSource(), new Mock<IAssistantConversationTokens>().Object), Guid.NewGuid(), question));
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Rules_allow_general_course_questions_and_protect_specific_tpi_facts()
    {
        var provider = new FakeProvider();
        var tokens = new Mock<IAssistantConversationTokens>();
        var owner = Guid.NewGuid();
        tokens.Setup(t => t.Protect(owner, "remote-id")).Returns("protected-id");
        var events = await Collect(new AskCourseAssistant(provider, new EmbeddedTpiStatementSource(), tokens.Object), owner, "  ¿Qué es un actor?  ");
        Assert.Equal("¿Qué es un actor?", provider.LastPrompt!.Question);
        Assert.Contains("conocimiento general", provider.LastPrompt.Instructions);
        Assert.Contains("No inventes fechas", provider.LastPrompt.Instructions);
        Assert.Contains("ClicREC", provider.LastPrompt.ReferenceText);
        Assert.IsType<CourseChatText>(events[0]);
        var completed = Assert.IsType<CourseChatCompleted>(events[1]);
        Assert.Equal("Gemini", completed.Provider); Assert.Equal("protected-id", completed.ConversationToken);
    }

    [Fact]
    public async Task Partial_failure_does_not_advance_history()
    {
        var tokens = new Mock<IAssistantConversationTokens>(MockBehavior.Strict);
        var ask = new AskCourseAssistant(new FakeProvider { Fail = true }, new EmbeddedTpiStatementSource(), tokens.Object);
        await using var events = ask.ExecuteAsync(Guid.NewGuid(), "Hola").GetAsyncEnumerator();
        Assert.True(await events.MoveNextAsync());
        Assert.IsType<CourseChatText>(events.Current);
        await Assert.ThrowsAsync<AssistantUnavailableException>(async () => await events.MoveNextAsync());
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_completed_reference_continues_only_its_own_chat_and_owner()
    {
        var protection = new EphemeralDataProtectionProvider();
        var tokens = new DataProtectedAssistantConversationTokens(protection, "Gemini/test", "course-chat");
        var provider = new FakeProvider();
        var owner = Guid.NewGuid();
        var ask = new AskCourseAssistant(provider, new EmbeddedTpiStatementSource(), tokens);
        var first = await Collect(ask, owner, "Primera");
        var token = Assert.IsType<CourseChatCompleted>(first[^1]).ConversationToken;
        await Collect(ask, owner, "Segunda", token);
        Assert.Equal("remote-id", provider.LastPrevious);
        var calls = provider.Calls;
        await Assert.ThrowsAsync<AssistantConversationExpiredException>(() => Collect(ask, Guid.NewGuid(), "Ajena", token));
        var tpiToken = new DataProtectedAssistantConversationTokens(protection, "Gemini/test").Protect(owner, "tpi-id");
        await Assert.ThrowsAsync<AssistantConversationExpiredException>(() => Collect(ask, owner, "Otro chat", tpiToken));
        Assert.Equal(calls, provider.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Completion_without_meaningful_text_never_advances_history(string text)
    {
        var tokens = new Mock<IAssistantConversationTokens>(MockBehavior.Strict);
        var ask = new AskCourseAssistant(new FakeProvider { Text = text }, new EmbeddedTpiStatementSource(), tokens.Object);
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => Collect(ask, Guid.NewGuid(), "Pregunta"));
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Oversized_provider_text_is_rejected_before_becoming_a_completed_answer()
    {
        var tokens = new Mock<IAssistantConversationTokens>(MockBehavior.Strict);
        var provider = new FakeProvider { Text = new string('x', FirstNet.Domain.ChatMessage.MaxAnswerLength + 1) };
        var ask = new AskCourseAssistant(provider, new EmbeddedTpiStatementSource(), tokens.Object);
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => Collect(ask, Guid.NewGuid(), "Pregunta"));
        tokens.VerifyNoOtherCalls();
    }

    private static async Task<List<CourseChatEvent>> Collect(AskCourseAssistant ask, Guid owner, string? question, string? token = null)
    { var result = new List<CourseChatEvent>(); await foreach (var e in ask.ExecuteAsync(owner, question, token)) result.Add(e); return result; }
    private sealed class FakeProvider : IStreamingAssistantProvider
    {
        public string Name => "Gemini"; public bool Fail { get; init; }
        public int Calls { get; private set; } public AssistantPrompt? LastPrompt { get; private set; }
        public string? LastPrevious { get; private set; }
        public string Text { get; init; } = "Respuesta";
        public async IAsyncEnumerable<AssistantStreamEvent> ReplyStreamAsync(AssistantPrompt prompt, string? previous = null,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            Calls++; LastPrompt = prompt; LastPrevious = previous;
            yield return new AssistantTextDelta(Text);
            await Task.Yield(); ct.ThrowIfCancellationRequested();
            if (Fail) throw new AssistantUnavailableException("Respuesta incompleta.");
            yield return new AssistantStreamCompleted("remote-id");
        }
    }
}
