using System.Collections.Concurrent;

namespace Esportify.Api.Services;

// Compteur partagé entre la suppression de tournois et d'événements.
// Enregistrement en mémoire : adapté à une instance locale de démonstration.
// Pour plusieurs serveurs, utiliser un stockage partagé (PostgreSQL/Redis).
/// <summary>Composant C# DeletionQuotaService.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class DeletionQuotaService
{
    /// <summary>Constante MaximumDeletions de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 3.</remarks>
    private const int MaximumDeletions = 3;
    /// <summary>Champ Window de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>Champ _states de type ConcurrentDictionary&lt;string, UserState&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ConcurrentDictionary<string, UserState> _states = new();

    /// <summary>Composant C# UserState.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private sealed class UserState
    {
        /// <summary>Propriété Mutex de type SemaphoreSlim.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
        public SemaphoreSlim Mutex { get; } = new(1, 1);
        /// <summary>Propriété Successes de type Queue&lt;DateTime&gt;.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
        public Queue<DateTime> Successes { get; } = new();
    }

    /// <summary>Opération : AcquireAsync (DeletionQuotaService).</summary>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;IAsyncDisposable&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetOrAdd, WaitAsync.</remarks>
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
    /// <summary>Opération : TryGetRetryAfter (DeletionQuotaService).</summary>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <param name="retryAfterSeconds">Paramètre retryAfterSeconds de type int.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetOrAdd, Prune, Add, Peek, Max, Ceiling.</remarks>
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

    /// <summary>Opération : RecordSuccess (DeletionQuotaService).</summary>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetOrAdd, Prune, Enqueue.</remarks>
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

    /// <summary>Opération : Prune (DeletionQuotaService).</summary>
    /// <param name="state">Paramètre state de type UserState.</param>
    /// <param name="utcNow">Date et heure UTC utilisées comme référence.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : TryPeek, Dequeue.</remarks>
    private static void Prune(UserState state, DateTime utcNow)
    {
        while (state.Successes.TryPeek(out var timestamp) &&
               utcNow - timestamp >= Window)
        {
            state.Successes.Dequeue();
        }
    }

    /// <summary>Composant C# Lease.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IAsyncDisposable.</remarks>
    private sealed class Lease : IAsyncDisposable
    {
        /// <summary>Champ _mutex de type SemaphoreSlim?.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        private readonly SemaphoreSlim? _mutex;

        /// <summary>Initialise une instance de Lease avec les dépendances indiquées par la signature.</summary>
        /// <param name="mutex">Paramètre mutex de type SemaphoreSlim?.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        public Lease(SemaphoreSlim? mutex) => _mutex = mutex;

        /// <summary>Opération : DisposeAsync (DeletionQuotaService.Lease).</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        public ValueTask DisposeAsync()
        {
            _mutex?.Release();
            return ValueTask.CompletedTask;
        }
    }
}