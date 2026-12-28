using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Ports;
using FirstNet.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
namespace FirstNet.IntegrationTests;

public sealed class CourseChatApiTests
{
    [Fact]
    public async Task Endpoint_flushes_text_before_provider_finishes()
    {
        var fake = new FakeStreamingProvider { WaitBeforeFinish = true };
        using var factory = new Factory(fake);
        using var client = Client(factory);
        await Login(client, "admin", "admin");
        using var request = await Request(client, "¿Qué es un actor?");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/event-stream", response.Content.Headers.ContentType!.MediaType);
            await using var events = SseParser.Create(await response.Content.ReadAsStreamAsync(timeout.Token))
                .EnumerateAsync(timeout.Token).GetAsyncEnumerator();
            Assert.True(await events.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3)));
            Assert.Equal("delta", events.Current.EventType);
            Assert.Contains("Un actor", events.Current.Data);
            Assert.False(fake.Finish.Task.IsCompleted);
            fake.Finish.TrySetResult();
            var types = new List<string> { events.Current.EventType };
            while (await events.MoveNextAsync()) types.Add(events.Current.EventType);
            Assert.Equal(new[] { "delta", "delta", "completed" }, types);
        }
        finally { fake.Finish.TrySetResult(); }
    }

    [Fact]
    public async Task Anonymous_and_missing_csrf_requests_never_call_the_provider()
    {
        var fake = new FakeStreamingProvider();
        using var factory = new Factory(fake);
        using var client = Client(factory);
        using var anonymous = await client.PostAsJsonAsync("/api/assistant/course/stream", new { question = "Hola" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        await Login(client, "admin", "admin");
        using var noCsrf = await client.PostAsJsonAsync("/api/assistant/course/stream", new { question = "Hola" });
        Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        Assert.Equal(0, fake.Calls);
    }

    [Fact]
    public async Task Partial_failure_is_an_error_event_and_never_a_completed_response()
    {
        var fake = new FakeStreamingProvider { FailAfterFirstText = true };
        using var factory = new Factory(fake);
        using var client = Client(factory);
        await Login(client, "admin", "admin");
        using var request = await Request(client, "Hola");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("event: delta", body);
        Assert.Contains("event: error", body);
        Assert.DoesNotContain("event: completed", body);
        Assert.DoesNotContain("conversationToken", body);
    }

    [Fact]
    public async Task Conversation_reference_cannot_cross_accounts_or_assistant_sections()
    {
        var fake = new FakeStreamingProvider();
        using var factory = new Factory(fake);
        using var admin = Client(factory);
        using var student = Client(factory);
        await Login(admin, "admin", "admin");
        await Login(student, "alumno", "2k6");
        var complete = await Completed(admin);
        var token = complete.GetProperty("conversationToken").GetString();
        Assert.Equal("Gemini", complete.GetProperty("provider").GetString());
        Assert.Equal("remote-1", complete.GetProperty("interactionId").GetString());
        using var otherRequest = await Request(student, "Seguir charla ajena", token);
        using var rejected = await student.SendAsync(otherRequest);
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        Assert.Equal(1, fake.Calls);
        var oldToken = await TpiToken(admin);
        using var wrongSection = await Request(admin, "Seguir otro asistente", oldToken);
        using var rejectedSection = await admin.SendAsync(wrongSection);
        Assert.Equal(HttpStatusCode.Conflict, rejectedSection.StatusCode);
        Assert.Equal(1, fake.Calls);
        using var validRequest = await Request(admin, "Continuar la charla propia", token);
        using var valid = await admin.SendAsync(validRequest);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Equal("remote-1", fake.Previous);
    }

    [Fact]
    public async Task Cancelling_the_http_request_propagates_to_the_provider()
    {
        var fake = new FakeStreamingProvider { WaitBeforeFinish = true };
        using var factory = new Factory(fake);
        using var client = Client(factory);
        await Login(client, "admin", "admin");
        using var request = await Request(client, "Hola");
        using var cancellation = new CancellationTokenSource();
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation.Token);
        cancellation.Cancel();
        response.Dispose(); // Tras recibir cabeceras, cerrar el cuerpo simula abortar fetch en el navegador.
        Assert.True(await fake.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(3)));
    }

    private static HttpClient Client(Factory factory) => factory.CreateClient(new WebApplicationFactoryClientOptions
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task<string> Csrf(HttpClient client)
    {
        using var doc = JsonDocument.Parse(await client.GetStringAsync("/api/auth/csrf"));
        return doc.RootElement.GetProperty("token").GetString()!;
    }
    private static async Task Login(HttpClient client, string username, string password)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            { Content = JsonContent.Create(new { username, password }) };
        request.Headers.Add("X-CSRF-TOKEN", await Csrf(client));
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }
    private static async Task<HttpRequestMessage> Request(HttpClient client, string question, string? conversationToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/course/stream")
            { Content = JsonContent.Create(new { question, conversationToken }) };
        request.Headers.Add("X-CSRF-TOKEN", await Csrf(client));
        return request;
    }
    private static async Task<JsonElement> Completed(HttpClient client)
    {
        using var request = await Request(client, "¿Qué es un actor?");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        await foreach (var frame in SseParser.Create(await response.Content.ReadAsStreamAsync()).EnumerateAsync())
            if (frame.EventType == "completed") { using var doc = JsonDocument.Parse(frame.Data); return doc.RootElement.Clone(); }
        throw new Exception("Missing completion");
    }
    private static async Task<string> TpiToken(HttpClient client)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/tpi/ask")
            { Content = JsonContent.Create(new { question = "TPI" }) };
        request.Headers.Add("X-CSRF-TOKEN", await Csrf(client));
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("conversationToken").GetString()!;
    }
    private sealed class Factory(FakeStreamingProvider fake) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IStreamingAssistantProvider>(); services.AddSingleton<IStreamingAssistantProvider>(fake);
                services.RemoveAll<IAssistantProvider>(); services.AddSingleton<IAssistantProvider>(new TpiProvider());
            });
        }
    }
    private sealed class TpiProvider : IAssistantProvider
    {
        public string Name => "Gemini"; public bool SupportsHistory => true;
        public Task<AssistantReply> ReplyAsync(AssistantPrompt prompt, string? previous = null, CancellationToken ct = default)
            => Task.FromResult(new AssistantReply("Respuesta TPI", "tpi-remote"));
    }
    private sealed class FakeStreamingProvider : IStreamingAssistantProvider
    {
        public string Name => "Gemini";
        public bool WaitBeforeFinish { get; init; } public bool FailAfterFirstText { get; init; }
        public int Calls { get; private set; } public string? Previous { get; private set; }
        public TaskCompletionSource Finish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async IAsyncEnumerable<AssistantStreamEvent> ReplyStreamAsync(AssistantPrompt prompt, string? previous = null,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            Calls++; Previous = previous;
            try
            {
                yield return new AssistantTextDelta("Un actor ");
                if (WaitBeforeFinish) await Finish.Task.WaitAsync(ct);
                if (FailAfterFirstText) throw new AssistantUnavailableException("Respuesta incompleta.");
                yield return new AssistantTextDelta("interactúa con el sistema.");
                yield return new AssistantStreamCompleted("remote-" + Calls);
            }
            finally { Cancelled.TrySetResult(ct.IsCancellationRequested); }
        }
    }
}
