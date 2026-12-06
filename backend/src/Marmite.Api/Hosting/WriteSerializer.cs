namespace Marmite.Api.Hosting;

/// <summary>
/// Sérialise les écritures lorsque le stockage en mémoire est utilisé, car il n'offre
/// pas de transaction (BR-711). Désactivé avec PostgreSQL, qui garantit l'intégrité
/// par jeton de concurrence.
/// </summary>
public sealed class WriteSerializer
{
    private readonly SemaphoreSlim? _gate;

    public WriteSerializer(bool enabled)
    {
        _gate = enabled ? new SemaphoreSlim(1, 1) : null;
    }

    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        if (_gate is null)
        {
            return NoopReleaser.Instance;
        }

        await _gate.WaitAsync(cancellationToken);

        return new Releaser(_gate);
    }

    private sealed class Releaser(SemaphoreSlim gate) : IDisposable
    {
        public void Dispose() => gate.Release();
    }

    private sealed class NoopReleaser : IDisposable
    {
        public static readonly NoopReleaser Instance = new();

        public void Dispose()
        {
        }
    }
}
