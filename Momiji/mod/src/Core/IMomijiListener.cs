namespace Momiji.Core;

/// <summary>Événements propres à Momiji, reçus par les pouvoirs, reliques et cartes qui l'implémentent.</summary>
public interface IMomijiListener
{
    /// <summary>Un Guet vient de se terminer.</summary>
    Task AfterScouted(PlayerChoiceContext ctx, Player player, IReadOnlyList<CardModel> kept, IReadOnlyList<CardModel> discarded) => Task.CompletedTask;

    /// <summary>Une carte Repérée vient d'être piochée.</summary>
    Task AfterSpottedDrawn(PlayerChoiceContext ctx, CardModel card) => Task.CompletedTask;

    /// <summary>Une Pièce vient d'être promue.</summary>
    Task AfterPromoted(PlayerChoiceContext ctx, Player player) => Task.CompletedTask;

    /// <summary>Une Riposte vient de frapper.</summary>
    Task AfterRiposte(PlayerChoiceContext ctx, Creature defender) => Task.CompletedTask;
}

/// <summary>Le Guet de ce joueur regarde plus de cartes.</summary>
public interface IScoutBonus
{
    int ExtraScout(Player player);
}

/// <summary>Les Pièces de ce joueur demandent moins de coups pour être promues.</summary>
public interface IPromotionDiscount
{
    int PromotionDiscount(Player player);
}

/// <summary>Attaque qui profite du Flair sans le réduire.</summary>
public interface IKeepsScent;

public static class MomijiEvents
{
    public static IEnumerable<T> Listeners<T>(ICombatState combat) => combat.IterateHookListeners().OfType<T>().ToList();

    public static async Task Raise(ICombatState? combat, Func<IMomijiListener, Task> call)
    {
        if (combat == null)
        {
            return;
        }
        foreach (IMomijiListener listener in Listeners<IMomijiListener>(combat))
        {
            if (CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }
            await call(listener);
        }
    }
}
