using System.Collections.Concurrent;

namespace Esportify.Api.Services;

// Compteur partagé entre la suppression de tournois et d'événements.
// Enregistrement en mémoire : adapté à une instance locale de démonstration.
// Pour plusieurs serveurs, utiliser un stockage partagé (PostgreSQL/Redis).
public sealed class DeletionQuotaService
{
    private const int MaximumDeletions = 3;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, UserState> _states = new();

    private sealed class UserState
    {
        public SemaphoreSlim Mutex { get; } = new(1, 1);
        public Queue<DateTime> Successes { get; } = new();
    }

    public async Task<IAsyncDisposable> AcquireAsync(
        string userId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (isAdmin)
        {
            return new Lease(null);
        }

        var state = _states.GetOrAdd(userId, _ => new UserState());
        await state.Mutex.WaitAsync(cancellationToken);
        return new Lease(state.Mutex);
    }

    // Pour les Players, appeler sous le verrou renvoyé par AcquireAsync.
    public bool TryGetRetryAfter(
        string userId, bool isAdmin, DateTime utcNow, out int retryAfterSeconds)
    {
        retryAfterSeconds = 0;
        if (isAdmin)
        {
            return false;
        }

        var state = _states.GetOrAdd(userId, _ => new UserState());
        Prune(state, utcNow);
        if (state.Successes.Count < MaximumDeletions)
        {
            return false;
        }

        var nextAllowed = state.Successes.Peek().Add(Window);
        retryAfterSeconds = Math.Max(1,
            (int)Math.Ceiling((nextAllowed - utcNow).TotalSeconds));
        return true;
    }

    public void RecordSuccess(string userId, bool isAdmin, DateTime utcNow)
    {
        if (isAdmin)
        {
            return;
        }

        var state = _states.GetOrAdd(userId, _ => new UserState());
        Prune(state, utcNow);
        state.Successes.Enqueue(utcNow);
    }

    private static void Prune(UserState state, DateTime utcNow)
    {
        while (state.Successes.TryPeek(out var timestamp) &&
               utcNow - timestamp >= Window)
        {
            state.Successes.Dequeue();
        }
    }

    private sealed class Lease : IAsyncDisposable
    {
        private readonly SemaphoreSlim? _mutex;

        public Lease(SemaphoreSlim? mutex) => _mutex = mutex;

        public ValueTask DisposeAsync()
        {
            _mutex?.Release();
            return ValueTask.CompletedTask;
        }
    }
}