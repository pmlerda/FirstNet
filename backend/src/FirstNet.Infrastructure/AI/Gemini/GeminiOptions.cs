namespace FirstNet.Infrastructure.AI.Gemini;

public sealed class GeminiOptions
{
    // Habilitar solo después de revisar que el proyecto sea Free Tier sin facturación.
    // Esta opción no consulta ni modifica la facturación en Google.
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gemini-3.5-flash-lite";
}
