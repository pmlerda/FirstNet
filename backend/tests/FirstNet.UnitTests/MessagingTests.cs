using FirstNet.Application.UseCases.Messaging;
using FirstNet.Application.Common.Exceptions;
using FirstNet.Domain;
using FirstNet.Infrastructure.Repository.InMemory;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure;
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
        await Assert.ThrowsAsync<ArgumentException>(() => new PublishMessage(publisher.Object).ExecuteAsync(text, "alumno"));
        publisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Oversized_text_is_rejected_without_publishing()
    {
        var publisher = new Mock<IMessagePublisher>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentException>(() => new PublishMessage(publisher.Object).ExecuteAsync(new string('x', 1001), "alumno"));
        publisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Publishing_keeps_sender_and_id_and_forwards_cancellation()
    {
        var publisher = new Mock<IMessagePublisher>();
        using var cancellation = new CancellationTokenSource();
        var result = await new PublishMessage(publisher.Object).ExecuteAsync("  Hola  ", "alumno", cancellation.Token);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Hola", result.Text);
        Assert.Equal("alumno", result.Sender);
        publisher.Verify(p => p.PublishAsync(result, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task Failed_publication_is_not_reported_as_success()
    {
        var publisher = new Mock<IMessagePublisher>();
        publisher.Setup(p => p.PublishAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>())).ThrowsAsync(new MessagingUnavailableException());
        await Assert.ThrowsAsync<MessagingUnavailableException>(() => new PublishMessage(publisher.Object).ExecuteAsync("Hola", "alumno"));
    }

    [Fact]
    public void Inbox_separates_sent_from_received_and_broadcasts_without_duplicates()
    {
        var inbox = new InMemoryMessageRepository();
        var sent = new GetSentMessages(inbox);
        var received = new GetReceivedMessages(inbox);
        var first = new Message(Guid.NewGuid(), "Hola", "alumno", DateTimeOffset.UtcNow);
        inbox.Add(first); inbox.Add(first);
        Assert.Single(sent.Execute("alumno"));
        Assert.Empty(sent.Execute("admin"));
        Assert.Empty(received.Execute("alumno"));
        Assert.Single(received.Execute("admin"));
        Assert.Single(received.Execute("otro-alumno"));
        var reply = first with { Id = Guid.NewGuid(), Sender = "admin", Text = "Respuesta" };
        inbox.Add(reply);
        Assert.Equal(reply.Id, Assert.Single(received.Execute("alumno")).Id);
        Assert.Equal(reply.Id, Assert.Single(sent.Execute("admin")).Id);
        for (var i = 0; i < 100; i++) inbox.Add(first with { Id = Guid.NewGuid() });
        var recent = sent.Execute("alumno");
        Assert.Equal(100, recent.Count);
        Assert.DoesNotContain(recent, item => item.Id == first.Id);
    }

    [Fact]
    public async Task Disabled_messaging_needs_no_broker_and_cannot_publish()
    {
        var services = new ServiceCollection().AddFirstNetInfrastructure(Config(new()));
        await using var provider = services.BuildServiceProvider();
        Assert.IsType<InMemoryMessageRepository>(provider.GetRequiredService<IMessageRepository>());
        Assert.IsType<InMemoryUserRepository>(provider.GetRequiredService<IUserRepository>());
        Assert.NotNull(provider.GetRequiredService<IPasswordService>());
        Assert.NotNull(provider.GetRequiredService<PublishMessage>());
        Assert.Empty(provider.GetRequiredService<GetSentMessages>().Execute("alumno"));
        Assert.Empty(provider.GetRequiredService<GetReceivedMessages>().Execute("alumno"));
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
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFirstNetInfrastructure(config));
    }

    private static IConfiguration Config(Dictionary<string, string?> values) => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
