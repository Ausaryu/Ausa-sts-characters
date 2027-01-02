using KasenIbaraki.Relics;

namespace KasenIbaraki.Rules;

/// <summary>
/// The detached arm of a player: away while one enemy has their <see cref="KasenHoldPower"/>, whose amount is the Grip.
/// Each player has their own arm.
/// </summary>
public static class Arm
{
    public const int MaxGrip = 10;
    private const int RecallDamagePerGrip = 3;

    public static KasenHoldPower? HoldOf(Player player) =>
        player.Creature.CombatState?.HittableEnemies
            .SelectMany(enemy => enemy.Powers.OfType<KasenHoldPower>())
            .FirstOrDefault(hold => hold.Applier == player.Creature);

    /// <summary>Zero for a card shown outside a fight.</summary>
    public static int GripOf(CardModel card) => card.IsMutable && card.Owner is { } owner ? HoldOf(owner)?.Amount ?? 0 : 0;

    public static bool IsAway(CardModel card) => GripOf(card) > 0;

    /// <summary>The enemy held by the player, else the one with the least HP: the first of them, so that every client picks the same.</summary>
    public static Creature? Prey(Player player) =>
        HoldOf(player)?.Owner ?? player.Creature.CombatState?.HittableEnemies.MinBy(enemy => enemy.CurrentHp);

    /// <summary>
    /// Sends the arm to the enemy, or tightens it there. A new prey gets 1 Weak, and the arm keeps <paramref name="keptShare"/> of the
    /// Grip it had on another one. If Artifact stops it, the arm stays where it was.
    /// </summary>
    public static async Task Hold(
        PlayerChoiceContext context, Player player, Creature target, int grip, CardModel? source, decimal keptShare = 0.5m)
    {
        if (target.IsDead)
        {
            return;
        }

        KasenHoldPower? former = HoldOf(player);
        if (former?.Owner == target)
        {
            await Tighten(context, former, grip, source);
            return;
        }

        await PowerCmd.Apply<WeakPower>(context, target, 1, player.Creature, source);
        int kept = (int)((former?.Amount ?? 0) * keptShare);
        int total = Math.Min(MaxGrip, kept + grip + KasenBandagedArm.LevelOf(player));
        await PowerCmd.Apply<KasenHoldPower>(context, target, total, player.Creature, source);
        if (former is not null && target.Powers.OfType<KasenHoldPower>().Any(hold => hold.Applier == player.Creature))
        {
            await PowerCmd.Remove(former);
        }
    }

    public static async Task Tighten(PlayerChoiceContext context, KasenHoldPower hold, int grip, CardModel? source)
    {
        int added = Math.Min(grip, MaxGrip - hold.Amount);
        if (added > 0)
        {
            await PowerCmd.ModifyAmount(context, hold, added, hold.Applier, source);
        }
    }

    public static async Task Tighten(PlayerChoiceContext context, Player player, int grip, CardModel? source)
    {
        if (HoldOf(player) is { } hold)
        {
            await Tighten(context, hold, grip, source);
        }
    }

    /// <summary>The arm comes back and hurts the enemy it held, or all of them. Does nothing if it is not away.</summary>
    public static async Task Recall(PlayerChoiceContext context, Player player, CardModel? source, int factor = 1, bool everyone = false)
    {
        if (HoldOf(player) is not { } hold)
        {
            return;
        }

        List<Creature> targets = everyone ? player.Creature.CombatState!.HittableEnemies.ToList() : [hold.Owner];
        int perGrip = RecallDamagePerGrip + KasenBandagedArm.LevelOf(player) + player.Creature.GetPowerAmount<KasenLoneArmPower>();
        int damage = hold.Amount * perGrip * factor;
        await PowerCmd.Remove(hold);
        await CreatureCmd.Damage(context, targets, damage, ValueProp.Unpowered, player.Creature, source, null);
    }
}
