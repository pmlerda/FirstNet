using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Ports;
using FirstNet.Application.UseCases.Assistant;
using FirstNet.Infrastructure;
using FirstNet.Infrastructure.AI.Gemini;
using FirstNet.Infrastructure.AI.Groq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace FirstNet.IntegrationTests;

public sealed class AssistantRegistrationTests
{
    [Theory]
    [InlineData("Gemini", true)]
    [InlineData("Groq", false)]
    public async Task Provider_composition_resolves_use_case_without_network_or_credentials(string provider, bool history)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AI:Provider"] = provider,
            ["Persistence:Provider"] = "InMemory",
            ["Messaging:Enabled"] = "false"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFirstNetInfrastructure(configuration);
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        await using var container = services.BuildServiceProvider();
        await using var scope = container.CreateAsyncScope();
        var adapter = scope.ServiceProvider.GetRequiredService<IAssistantProvider>();
        if (history) Assert.IsType<GeminiNonStreamingAssistantProvider>(adapter);
        else Assert.IsType<GroqNonStreamingAssistantProvider>(adapter);
        Assert.Equal(provider, adapter.Name);
        var ask = scope.ServiceProvider.GetRequiredService<AskTpiAssistant>();
        Assert.Equal(history, ask.SupportsHistory);
        // Sin habilitación/clave, no debe llegar a la red aunque toda la composición sea válida.
        await Assert.ThrowsAsync<AssistantUnavailableException>(() => ask.ExecuteAsync(Guid.NewGuid(), "¿Qué dice el enunciado?"));
    }

    [Fact]
    public void Unknown_provider_cannot_silently_fall_back_to_another_service()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["AI:Provider"] = "Unknown" }).Build();
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFirstNetInfrastructure(configuration));
    }
}
