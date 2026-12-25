using Marmite.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Marmite.Infrastructure;

internal static class PersistenceExtensions
{
    /// <summary>
    /// Enregistre les changements en traduisant les conflits (jeton de concurrence,
    /// contrainte d'unicité) en <see cref="ConcurrencyConflictException"/>, que l'API
    /// renvoie en 409 (BR-711).
    /// </summary>
    public static async Task SaveWithConflictMappingAsync(
        this DbContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConcurrencyConflictException(exception);
        }
    }
}
