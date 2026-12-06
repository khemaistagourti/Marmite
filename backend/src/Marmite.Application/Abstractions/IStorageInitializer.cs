namespace Marmite.Application.Abstractions;

/// <summary>
/// Prépare le stockage au démarrage (migrations de schéma, etc.).
/// </summary>
public interface IStorageInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken);
}
