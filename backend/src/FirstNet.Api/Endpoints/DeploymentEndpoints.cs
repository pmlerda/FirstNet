using System.Reflection;
namespace FirstNet.Api.Endpoints;

public static class DeploymentEndpoints
{
    public static void MapDeploymentEndpoints(this WebApplication app)
    {
        var information = typeof(DeploymentEndpoints).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
        var parts = information.Split('+', 2);
        app.MapGet("/api/version", () => Results.Ok(new
        {
            version = parts[0],
            commit = parts.Length == 2 ? parts[1] : "unknown"
        }));
    }
}
