using FirstNet.Application.Ports;
namespace FirstNet.Infrastructure.Tpi.Statement;

public sealed class EmbeddedTpiStatementSource : ITpiStatementSource
{
    private readonly string text = Load();

    public string Read() => text;

    private static string Load()
    {
        using var stream = typeof(EmbeddedTpiStatementSource).Assembly
            .GetManifestResourceStream("FirstNet.Tpi.Enunciado2026")
            ?? throw new InvalidOperationException("No se encontró el enunciado del TPI.");
        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd();
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException("El enunciado del TPI está vacío.");
        return text;
    }
}
