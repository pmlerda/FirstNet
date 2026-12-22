namespace FirstNet.Infrastructure.AI.Groq;

public sealed class GroqOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "openai/gpt-oss-20b";
}
