using FirstNet.Application.Messaging;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class MessagingTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_text_is_rejected_without_publishing(string? text)
    {
        var publisher = new Mock<IMessagePublisher>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentException>(() => new PublishDemoMessage(publisher.Object).ExecuteAsync(text, "alumno"));
        publisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Oversized_text_is_rejected_without_publishing()
    {
        var publisher = new Mock<IMessagePublisher>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentException>(() => new PublishDemoMessage(publisher.Object).ExecuteAsync(new string('x', 1001), "alumno"));
        publisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Publishing_keeps_sender_and_id_and_forwards_cancellation()
    {
        var publisher = new Mock<IMessagePublisher>();
        using var cancellation = new CancellationTokenSource();
        var result = await new PublishDemoMessage(publisher.Object).ExecuteAsync("  Hola  ", "alumno", cancellation.Token);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Hola", result.Text);
        Assert.Equal("alumno", result.Sender);
        publisher.Verify(p => p.PublishAsync(result, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task Failed_publication_is_not_reported_as_success()
    {
        var publisher = new Mock<IMessagePublisher>();
        publisher.Setup(p => p.PublishAsync(It.IsAny<DemoMessage>(), It.IsAny<CancellationToken>())).ThrowsAsync(new MessagingUnavailableException());
        await Assert.ThrowsAsync<MessagingUnavailableException>(() => new PublishDemoMessage(publisher.Object).ExecuteAsync("Hola", "alumno"));
    }

    [Fact]
    public void Inbox_is_private_bounded_and_deduplicates_redelivery()
    {
        var inbox = new InMemoryMessageInbox();
        var first = new DemoMessage(Guid.NewGuid(), "Hola", "alumno", DateTimeOffset.UtcNow);
        inbox.Add(first); inbox.Add(first);
        Assert.Single(inbox.ReadFor("alumno"));
        Assert.Empty(inbox.ReadFor("admin"));
        for (var i = 0; i < 100; i++) inbox.Add(first with { Id = Guid.NewGuid() });
        var recent = inbox.ReadFor("alumno");
        Assert.Equal(100, recent.Count);
        Assert.DoesNotContain(recent, item => item.Message.Id == first.Id);
    }

    [Fact]
    public async Task Disabled_messaging_needs_no_broker_and_cannot_publish()
    {
        var services = new ServiceCollection().AddFirstNetMessaging(Config(new()));
        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IMessagePublisher>();
        await Assert.ThrowsAsync<MessagingUnavailableException>(() => publisher.PublishAsync(new(Guid.NewGuid(), "Hola", "alumno", DateTimeOffset.UtcNow)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://localhost")]
    [InlineData("amqp://user:pass@example.com")]
    public void Enabled_messaging_requires_amqp_and_tls_for_remote_brokers(string? connection)
    {
        var config = Config(new() { ["Messaging:Enabled"] = "true", ["ConnectionStrings:RabbitMq"] = connection });
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFirstNetMessaging(config));
    }

    private static IConfiguration Config(Dictionary<string, string?> values) => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
