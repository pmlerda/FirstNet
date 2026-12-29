using FirstNet.Application.Ports;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Infrastructure.AI.Gemini;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class GeminiStreamingAssistantTests
{
    private static readonly AssistantPrompt Prompt = new("Instrucciones", "Material del TPI", "¿Qué es un actor?");
    private const string Start = """{"event_type":"step.start","index":0,"step":{"type":"model_output"}}""";
    private const string Delta = """{"event_type":"step.delta","index":0,"delta":{"type":"text","text":"Un actor"}}""";
    private const string Complete = """{"event_type":"interaction.completed","interaction":{"id":"turn-1","status":"completed"}}""";
    private static string Frame(string json) => "data: " + json + "\n\n";

    [Theory]
    [InlineData(false, "key", "model")]
    [InlineData(true, "", "model")]
    [InlineData(true, "key", "")]
    public async Task Disabled_or_unconfigured_stream_does_not_contact_provider(bool enabled, string key, string model)
    {
        var handler = new StubHandler((_, _) => throw new Exception("No network expected"));
        using var client = new HttpClient(handler);
        var provider = new GeminiStreamingAssistantProvider(client, new GeminiOptions { Enabled = enabled, ApiKey = key, Model = model });
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => Collect(provider));
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("previous-turn")]
    public async Task Sends_streaming_contract_and_keeps_instructions_on_follow_up(string? previous)
    {
        var handler = new StubHandler(async (request, ct) =>
        {
            Assert.Equal("https://generativelanguage.googleapis.com/v1/interactions", request.RequestUri!.AbsoluteUri);
            Assert.Equal("key", Assert.Single(request.Headers.GetValues("x-goog-api-key")));
            Assert.Contains(request.Headers.Accept, value => value.MediaType == "text/event-stream");
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var root = body.RootElement;
            Assert.True(root.GetProperty("stream").GetBoolean());
            Assert.True(root.GetProperty("store").GetBoolean());
            Assert.Equal(Prompt.Instructions, root.GetProperty("system_instruction").GetString());
            Assert.Equal(1024, root.GetProperty("generation_config").GetProperty("max_output_tokens").GetInt32());
            Assert.False(root.TryGetProperty("tools", out _));
            if (previous is null)
            {
                Assert.Contains(Prompt.ReferenceText, root.GetProperty("input").GetString());
                Assert.False(root.TryGetProperty("previous_interaction_id", out _));
            }
            else
            {
                Assert.Equal(Prompt.Question, root.GetProperty("input").GetString());
                Assert.Equal(previous, root.GetProperty("previous_interaction_id").GetString());
            }
            return Sse(Frame(Start) + Frame(Delta) + Frame(Complete));
        });
        using var client = new HttpClient(handler);
        var events = await Collect(Create(client), previous);
        Assert.Equal("Un actor", Assert.IsType<AssistantTextDelta>(events[0]).Text);
        Assert.Equal("turn-1", Assert.IsType<AssistantStreamCompleted>(events[1]).ContinuationId);
    }

    [Fact]
    public async Task First_text_is_available_while_upstream_is_still_open()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var source = new GatedStream(Frame(Start) + Frame(Delta), Frame(Complete), gate.Task);
        var handler = new StubHandler((_, _) => Task.FromResult(Sse(source)));
        using var client = new HttpClient(handler);
        await using var events = Create(client).ReplyStreamAsync(Prompt).GetAsyncEnumerator();
        try
        {
            Assert.True(await events.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3)));
            Assert.Equal("Un actor", Assert.IsType<AssistantTextDelta>(events.Current).Text);
            Assert.False(gate.Task.IsCompleted);
        }
        finally { gate.TrySetResult(); }
        Assert.True(await events.MoveNextAsync());
        Assert.IsType<AssistantStreamCompleted>(events.Current);
    }

    [Fact]
    public async Task Does_not_expose_thought_text_or_duplicate_final_resource()
    {
        var frames = Frame("""{"event_type":"step.start","index":5,"step":{"type":"thought"}}""") +
            Frame("""{"event_type":"step.delta","index":5,"delta":{"type":"text","text":"PRIVATE"}}""") +
            Frame(Start) + Frame(Delta) + Frame(Complete);
        using var client = new HttpClient(new StubHandler((_, _) => Task.FromResult(Sse(frames))));
        var events = await Collect(Create(client));
        Assert.Equal(2, events.Count);
        Assert.Equal("Un actor", Assert.IsType<AssistantTextDelta>(events[0]).Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("data: invalid-json\n\n")]
    [InlineData("data: {\"event_type\":\"error\",\"error\":{\"message\":\"PRIVATE key\"}}\n\n")]
    [InlineData("data: {\"event_type\":\"interaction.completed\",\"interaction\":{\"id\":\"turn\",\"status\":\"incomplete\"}}\n\n")]
    public async Task Failed_or_truncated_stream_keeps_partial_text_without_a_completion(string ending)
    {
        using var client = new HttpClient(new StubHandler((_, _) => Task.FromResult(Sse(Frame(Start) + Frame(Delta) + ending))));
        await using var events = Create(client).ReplyStreamAsync(Prompt).GetAsyncEnumerator();
        Assert.True(await events.MoveNextAsync());
        Assert.IsType<AssistantTextDelta>(events.Current);
        var error = await Assert.ThrowsAsync<AssistantUnavailableException>(async () => await events.MoveNextAsync());
        Assert.DoesNotContain("PRIVATE", error.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Http_error_is_sanitized_without_retries(HttpStatusCode status)
    {
        var handler = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("PRIVATE") }));
        using var client = new HttpClient(handler);
        var error = await Assert.ThrowsAsync<AssistantUnavailableException>(() => Collect(Create(client)));
        Assert.DoesNotContain("PRIVATE", error.Message);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Stale_conversation_is_reported_without_a_fallback_request()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        using var client = new HttpClient(handler);
        await Assert.ThrowsAsync<AssistantConversationExpiredException>(() => Collect(Create(client), "old-id"));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Cancellation_interrupts_reading_instead_of_becoming_a_completion()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var source = new GatedStream(Frame(Start) + Frame(Delta), Frame(Complete), gate.Task);
        using var client = new HttpClient(new StubHandler((_, _) => Task.FromResult(Sse(source))));
        using var cts = new CancellationTokenSource();
        await using var events = Create(client).ReplyStreamAsync(Prompt, cancellationToken: cts.Token).GetAsyncEnumerator();
        Assert.True(await events.MoveNextAsync());
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await events.MoveNextAsync());
    }

    private static GeminiStreamingAssistantProvider Create(HttpClient client) => new(client,
        new GeminiOptions { Enabled = true, ApiKey = "key", Model = "model" });
    private static async Task<List<AssistantStreamEvent>> Collect(GeminiStreamingAssistantProvider provider, string? previous = null)
    { var result = new List<AssistantStreamEvent>(); await foreach (var e in provider.ReplyStreamAsync(Prompt, previous)) result.Add(e); return result; }
    private static HttpResponseMessage Sse(string body) => Sse(new MemoryStream(Encoding.UTF8.GetBytes(body)));
    private static HttpResponseMessage Sse(Stream body)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(body) };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/event-stream");
        return response;
    }
    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        { Calls++; return send(request, ct); }
    }
    private sealed class GatedStream(string prefix, string suffix, Task gate) : Stream
    {
        private readonly byte[] first = Encoding.UTF8.GetBytes(prefix), last = Encoding.UTF8.GetBytes(suffix);
        private int position;
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (position >= first.Length) await gate.WaitAsync(ct);
            var bytes = position < first.Length ? first : last;
            var offset = position < first.Length ? position : position - first.Length;
            var count = Math.Min(buffer.Length, bytes.Length - offset);
            bytes.AsMemory(offset, count).CopyTo(buffer); position += count; return count;
        }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] b, int o, int c) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException();
        public override void SetLength(long n) => throw new NotSupportedException();
        public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
    }
}
