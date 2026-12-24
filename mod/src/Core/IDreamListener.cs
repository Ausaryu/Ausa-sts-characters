namespace Doremi.Core;

/// <summary>Événements propres à Doremy, reçus par les pouvoirs, reliques et cartes qui l'implémentent.</summary>
public interface IDreamListener
{
    /// <summary>Une carte vient de quitter le Songe en se réveillant.</summary>
    Task AfterAwakened(PlayerChoiceContext ctx, CardModel card) => Task.CompletedTask;

    /// <summary>Une carte du Songe vient d'être Dévorée.</summary>
    Task AfterDevoured(PlayerChoiceContext ctx, Player player, CardModel card) => Task.CompletedTask;

    /// <summary>Un ennemi vient de s'assoupir.</summary>
    Task AfterDozedOff(PlayerChoiceContext ctx, Creature enemy) => Task.CompletedTask;

    /// <summary>Un ennemi vient de se réveiller (attaque ou fin de son tour).</summary>
    Task AfterWokeUp(PlayerChoiceContext ctx, Creature enemy) => Task.CompletedTask;
}

/// <summary>Fait se réveiller des cartes supplémentaires au début du tour de son propriétaire.</summary>
public interface IExtraAwaken
{
    int ExtraAwaken(Player player);
}

/// <summary>Attaque qui profite du bonus contre un ennemi Assoupi sans le réveiller.</summary>
public interface ISilentAttack;

public static class DreamEvents
{
    public static async Task Raise(ICombatState? combat, Func<IDreamListener, Task> call)
    {
        if (combat == null)
        {
            return;
        }
        foreach (IDreamListener listener in combat.IterateHookListeners().OfType<IDreamListener>().ToList())
        {
            if (CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }
            await call(listener);
        }
    }
}
