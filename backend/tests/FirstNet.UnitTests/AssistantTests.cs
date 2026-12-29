using FirstNet.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using FirstNet.Infrastructure.Tpi.Statement;
using System.Net;
using System.Text;
using System.Text.Json;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Ports;
using FirstNet.Application.UseCases.Assistant;
using FirstNet.Infrastructure.AI.Groq;
using Moq;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class AssistantTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static IAssistantConversationTokens Tokens() => new DataProtectedAssistantConversationTokens(new EphemeralDataProtectionProvider(), "Groq/test");
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Invalid_question_does_not_call_provider(string? question)
    {
        var provider = new Mock<IAssistantProvider>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentException>(() => new AskTpiAssistant(provider.Object, new EmbeddedTpiStatementSource(), Tokens()).ExecuteAsync(UserId, question));
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Oversized_question_does_not_call_provider()
    {
        var provider = new Mock<IAssistantProvider>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentException>(() => new AskTpiAssistant(provider.Object, new EmbeddedTpiStatementSource(), Tokens()).ExecuteAsync(UserId, new string('x', 2001)));
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Use_case_trims_question_and_forwards_cancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var provider = new Mock<IAssistantProvider>();
        provider.Setup(p => p.ReplyAsync(It.Is<AssistantPrompt>(q => q.Question == "Hola" && q.ReferenceText.Contains("ClicREC") && q.Instructions.Contains("Solo puedo responder")), null, cancellation.Token)).ReturnsAsync(new AssistantReply("Respuesta"));
        Assert.Equal("Respuesta", (await new AskTpiAssistant(provider.Object, new EmbeddedTpiStatementSource(), Tokens()).ExecuteAsync(UserId, " Hola ", cancellationToken: cancellation.Token)).Answer);
        provider.Verify(p => p.ReplyAsync(It.Is<AssistantPrompt>(q => q.Question == "Hola" && q.ReferenceText.Contains("ClicREC") && q.Instructions.Contains("Solo puedo responder")), null, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task Adapter_sends_credentials_and_question_and_extracts_content()
    {
        var handler = new StubHandler(async request =>
        {
            Assert.Equal("https://api.groq.com/openai/v1/chat/completions", request.RequestUri!.ToString());
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.Equal("test-key", request.Headers.Authorization.Parameter);
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.Equal("test-model", json.RootElement.GetProperty("model").GetString());
            Assert.Equal("Hola", json.RootElement.GetProperty("messages")[2].GetProperty("content").GetString());
            Assert.Equal("Test instructions", json.RootElement.GetProperty("messages")[0].GetProperty("content").GetString());
            Assert.Contains("Test reference", json.RootElement.GetProperty("messages")[1].GetProperty("content").GetString());
            return Response(HttpStatusCode.OK, """{"choices":[{"message":{"content":" Respuesta "}}]}""");
        });
        Assert.Equal("Respuesta", (await Create(handler).ReplyAsync(Prompt())).Answer);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Provider_error_never_exposes_upstream_body(HttpStatusCode status)
    {
        var handler = new StubHandler(_ => Task.FromResult(Response(status, "private-provider-detail")));
        var error = await Assert.ThrowsAsync<AssistantUnavailableException>(() => Create(handler).ReplyAsync(Prompt()));
        Assert.DoesNotContain("private-provider-detail", error.Message);
        Assert.DoesNotContain("test-key", error.Message);
    }

    [Theory]
    [InlineData("invalid-json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"choices\":[null]}")]
    [InlineData("{\"choices\":[{\"message\":null}]}")]
    [InlineData("{}")]
    [InlineData("{\"choices\":[]}")]
    [InlineData("{\"choices\":[{\"message\":{\"content\":null}}]}")]
    public async Task Empty_or_malformed_response_is_handled(string body)
    {
        var handler = new StubHandler(_ => Task.FromResult(Response(HttpStatusCode.OK, body)));
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => Create(handler).ReplyAsync(Prompt()));
    }

    [Fact]
    public async Task Missing_key_does_not_make_a_network_call()
    {
        var handler = new StubHandler(_ => throw new Exception("Should not call"));
        var adapter = new GroqNonStreamingAssistantProvider(new HttpClient(handler), new GroqOptions());
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => adapter.ReplyAsync(Prompt()));
    }

    [Fact]
    public async Task Timeout_is_sanitized_but_user_cancellation_is_preserved()
    {
        var handler = new StubHandler(_ => throw new TaskCanceledException("private detail"));
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => Create(handler).ReplyAsync(Prompt()));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(handler).ReplyAsync(Prompt(), cancellationToken: cancellation.Token));
    }

    [Fact]
    public void Embedded_statement_includes_all_pages_and_visual_tables()
    {
        var text = new EmbeddedTpiStatementSource().Read();
        foreach (var expected in new[] { "Página 1", "Página 2", "Página 3", "Página 4", "Página 5", "MySQL", "48", "96", "185 unidades", "12 m³" })
            Assert.Contains(expected, text);
    }

    private static AssistantPrompt Prompt() => new("Test instructions", "Test reference", "Hola");

    private static GroqNonStreamingAssistantProvider Create(HttpMessageHandler handler) => new(new HttpClient(handler),
        new GroqOptions { ApiKey = "test-key", Model = "test-model" });
    private static HttpResponseMessage Response(HttpStatusCode status, string body) => new(status)
        { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => send(request);
    }
}
