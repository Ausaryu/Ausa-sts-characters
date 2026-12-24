namespace Doremi.Core;

/// <summary>Somnolence → Assoupi → réveil → Terreur nocturne.</summary>
public static class SleepCmd
{
    public const int BaseThreshold = 10;
    private const int MinThreshold = 4;
    private const int ThresholdPerExtraPlayer = 5;

    public static bool IsDozing(Creature? creature) => creature != null && creature.HasPower<DozingPower>();

    /// <summary>Somnolence nécessaire pour assoupir un ennemi : 10, +5 par joueur supplémentaire, réduit par Dette de sommeil.</summary>
    public static int Threshold(ICombatState? combat)
    {
        if (combat == null)
        {
            return BaseThreshold;
        }
        int extra = ThresholdPerExtraPlayer * Math.Max(0, combat.Players.Count - 1);
        int debt = combat.Players.Sum(p => p.Creature.GetPowerAmount<SleepDebtPower>());
        return Math.Max(MinThreshold, BaseThreshold + extra - debt);
    }

    /// <summary>Assoupit l'ennemi si sa Somnolence atteint le seuil. Sans effet s'il dort déjà : le surplus est conservé.</summary>
    public static async Task CheckThreshold(PlayerChoiceContext ctx, Creature enemy, Creature? applier)
    {
        DrowsyPower? drowsy = enemy.GetPower<DrowsyPower>();
        if (drowsy == null || enemy.IsDead || IsDozing(enemy))
        {
            return;
        }
        int threshold = Threshold(enemy.CombatState);
        if (drowsy.Amount < threshold)
        {
            return;
        }
        await PowerCmd.ModifyAmount(ctx, drowsy, -threshold, null, null);
        await DozeOff(ctx, enemy, applier, null);
    }

    public static async Task DozeOff(PlayerChoiceContext ctx, Creature enemy, Creature? applier, CardModel? source)
    {
        if (enemy.IsDead || IsDozing(enemy))
        {
            return;
        }
        await PowerCmd.Apply<DozingPower>(ctx, enemy, 1m, applier, source);
        if (IsDozing(enemy))
        {
            await DreamEvents.Raise(enemy.CombatState, l => l.AfterDozedOff(ctx, enemy));
        }
    }

    public static async Task WakeUp(PlayerChoiceContext ctx, Creature enemy)
    {
        DozingPower? dozing = enemy.GetPower<DozingPower>();
        if (dozing == null)
        {
            return;
        }
        ICombatState? combat = enemy.CombatState;
        await PowerCmd.Remove(dozing);
        await DreamEvents.Raise(combat, l => l.AfterWokeUp(ctx, enemy));
        if (enemy.IsAlive && enemy.GetPower<NightTerrorPower>() is { } terror)
        {
            await terror.Trigger(ctx, fade: true);
        }
        if (enemy.IsAlive)
        {
            await CheckThreshold(ctx, enemy, null);
        }
    }
}
