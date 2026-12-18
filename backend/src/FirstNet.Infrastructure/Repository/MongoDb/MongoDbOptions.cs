using System.Text.RegularExpressions;
namespace FirstNet.Infrastructure.Repository.MongoDb;

public sealed class MongoDbOptions
{
    public string DatabaseName { get; set; } = "FirstNet";
    public string CollectionName { get; set; } = "Users";
    public bool InitializeDatabase { get; set; }

    public void Validate()
    {
        if (!ValidName(DatabaseName) || !ValidName(CollectionName))
            throw new InvalidOperationException("Configurá Persistence:MongoDb:DatabaseName y CollectionName con letras, números, guiones o guiones bajos (1 a 100 caracteres).");
    }
    private static bool ValidName(string? value) => value is not null
        && Regex.IsMatch(value, "^[a-zA-Z0-9_-]{1,100}$", RegexOptions.CultureInvariant);
}
