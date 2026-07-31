namespace Marmite.SharedKernel.Primitives;

/// <summary>
/// Représente une erreur métier ou technique.
/// </summary>
public sealed record Error(string Code, string Description)
{
    /// <summary>
    /// Représente l'absence d'erreur.
    /// </summary>
    public static readonly Error None = new(
        string.Empty,
        string.Empty);

    public override string ToString()
        => $"{Code} - {Description}";
}
