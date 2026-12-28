using FirstNet.Application.Ports;
using System.Net;
using System.Text;
using System.Text.Json;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Infrastructure.AI.Gemini;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class GeminiNonStreamingAssistantTests
{
    private static readonly AssistantPrompt Prompt = new("Reglas del TPI", "Enunciado de referencia", "¿Qué formatos admite?");
    private const string Complete = """{"id":"turn-1","status":"completed","steps":[{"type":"thought","content":[{"type":"text","text":"private reasoning"}]},{"type":"model_output","content":[{"type":"text","text":" JPG y "},{"type":"text","text":"PNG. "}]}]}""";

    [Theory]
    [InlineData(false, "test-key", "test-model")]
    [InlineData(true, "", "test-model")]
    [InlineData(true, "test-key", "")]
    public async Task Disabled_or_unconfigured_provider_never_sends_requests(bool enabled, string key, string model)
    {
        var handler = new StubHandler((_, _) => throw new Exception("Network must not be used"));
        using var client = new HttpClient(handler);
        var provider = new GeminiNonStreamingAssistantProvider(client, new GeminiOptions { Enabled = enabled, ApiKey = key, Model = model });
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => provider.ReplyAsync(Prompt));
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task First_turn_sends_reference_and_rules_and_only_extracts_final_text()
    {
        var handler = new StubHandler(async (request, ct) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://generativelanguage.googleapis.com/v1/interactions", request.RequestUri!.AbsoluteUri);
            Assert.Equal("test-key", Assert.Single(request.Headers.GetValues("x-goog-api-key")));
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var root = body.RootElement;
            Assert.Equal("test-model", root.GetProperty("model").GetString());
            Assert.Equal(Prompt.Instructions, root.GetProperty("system_instruction").GetString());
            Assert.Contains(Prompt.ReferenceText, root.GetProperty("input").GetString());
            Assert.Contains(Prompt.Question, root.GetProperty("input").GetString());
            Assert.True(root.GetProperty("store").GetBoolean());
            Assert.False(root.GetProperty("stream").GetBoolean());
            Assert.False(root.TryGetProperty("previous_interaction_id", out _));
            Assert.Equal(1024, root.GetProperty("generation_config").GetProperty("max_output_tokens").GetInt32());
            Assert.False(root.TryGetProperty("tools", out _));
            return Response(HttpStatusCode.OK, Complete);
        });
        using var client = new HttpClient(handler);
        var reply = await Create(client).ReplyAsync(Prompt);
        Assert.Equal("JPG y PNG.", reply.Answer);
        Assert.Equal("turn-1", reply.ContinuationId);
        Assert.DoesNotContain("private", reply.Answer);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Follow_up_sends_new_question_and_previous_id_without_resending_material()
    {
        var handler = new StubHandler(async (request, ct) =>
        {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            Assert.Equal("turn-previous", body.RootElement.GetProperty("previous_interaction_id").GetString());
            Assert.Equal(Prompt.Question, body.RootElement.GetProperty("input").GetString());
            // Las instrucciones no se heredan: se vuelven a enviar en cada turno.
            Assert.Equal(Prompt.Instructions, body.RootElement.GetProperty("system_instruction").GetString());
            return Response(HttpStatusCode.OK, Complete);
        });
        using var client = new HttpClient(handler);
        await Create(client).ReplyAsync(Prompt, "turn-previous");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.PaymentRequired)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Upstream_errors_are_sanitized_and_not_retried(HttpStatusCode status)
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Response(status, "private detail test-key")));
        using var client = new HttpClient(handler);
        var error = await Assert.ThrowsAsync<AssistantUnavailableException>(() => Create(client).ReplyAsync(Prompt));
        Assert.DoesNotContain("private", error.Message);
        Assert.DoesNotContain("test-key", error.Message);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Unusable_remote_conversation_requires_explicit_restart(HttpStatusCode status)
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Response(status, "private detail")));
        using var client = new HttpClient(handler);
        await Assert.ThrowsAsync<AssistantConversationExpiredException>(() => Create(client).ReplyAsync(Prompt, "old-id"));
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData("invalid-json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"id\":\"id\",\"status\":\"completed\",\"steps\":[]}")]
    [InlineData("{\"id\":\"id\",\"status\":\"incomplete\",\"steps\":[{\"type\":\"model_output\",\"content\":[{\"type\":\"text\",\"text\":\"Partial answer\"}]}]}")]
    [InlineData("{\"status\":\"completed\",\"steps\":[{\"type\":\"model_output\",\"content\":[{\"type\":\"text\",\"text\":\"No id\"}]}]}")]
    [InlineData("{\"id\":\"id\",\"status\":\"completed\",\"steps\":[null,{}, {\"type\":\"thought\",\"content\":[{\"type\":\"text\",\"text\":\"Private\"}]}]}")]
    public async Task Invalid_or_incomplete_response_is_not_presented_as_a_valid_turn(string body)
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Response(HttpStatusCode.OK, body)));
        using var client = new HttpClient(handler);
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => Create(client).ReplyAsync(Prompt));
    }

    [Fact]
    public async Task Timeout_and_network_error_are_sanitized_and_caller_cancellation_is_preserved()
    {
        using var timeoutClient = new HttpClient(new StubHandler((_, _) => throw new TaskCanceledException("private")));
        Assert.DoesNotContain("private", (await Assert.ThrowsAsync<AssistantUnavailableException>(() => Create(timeoutClient).ReplyAsync(Prompt))).Message);
        using var failedClient = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("private")));
        Assert.DoesNotContain("private", (await Assert.ThrowsAsync<AssistantUnavailableException>(() => Create(failedClient).ReplyAsync(Prompt))).Message);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var handler = new StubHandler((_, _) => throw new Exception("Should not send"));
        using var cancelledClient = new HttpClient(handler);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(cancelledClient).ReplyAsync(Prompt, cancellationToken: cts.Token));
        Assert.Equal(0, handler.Calls);
    }

    private static GeminiNonStreamingAssistantProvider Create(HttpClient client) => new(client,
        new GeminiOptions { Enabled = true, ApiKey = "test-key", Model = "test-model" });
    private static HttpResponseMessage Response(HttpStatusCode status, string body) => new(status)
        { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        { Calls++; return send(request, ct); }
    }
}
