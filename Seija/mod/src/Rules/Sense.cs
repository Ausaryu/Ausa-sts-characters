using System.Runtime.CompilerServices;
using SeijaKijin.Cards;
using SeijaKijin.Relics;

namespace SeijaKijin.Rules;

/// <summary>
/// The sense of a player: Upright at the start of each combat, or Reversed while they have <see cref="SeijaReversedPower"/>.
/// It lasts between turns, and each player has their own.
/// </summary>
public static class Sense
{
    private static readonly ConditionalWeakTable<PlayerCombatState, FlipCount> s_flips = new();

    public static bool IsReversed(Player player) => player.Creature.HasPower<SeijaReversedPower>();

    /// <summary>False for a card shown outside a run, which has no owner.</summary>
    public static bool IsReversed(CardModel card) => card.IsMutable && card.Owner is { } owner && IsReversed(owner);

    /// <summary>How many times the player turned over during their current turn.</summary>
    public static int FlipsThisTurn(Player player) =>
        player.PlayerCombatState is { } state && s_flips.TryGetValue(state, out FlipCount? count) && count.Turn == state.TurnNumber
            ? count.Flips
            : 0;

    public static int FlipsThisTurn(CardModel card) => card.IsMutable && card.Owner is { } owner ? FlipsThisTurn(owner) : 0;

    public static int FlipsThisCombat(CardModel card) =>
        card.IsMutable && card.Owner?.PlayerCombatState is { } state && s_flips.TryGetValue(state, out FlipCount? count) ? count.Total : 0;

    public static Task Flip(PlayerChoiceContext context, Player player, CardModel? source = null) =>
        Set(context, player, !IsReversed(player), source);

    /// <summary>Does nothing if the player already has this sense: only a change counts as a flip.</summary>
    public static async Task Set(PlayerChoiceContext context, Player player, bool reversed, CardModel? source = null)
    {
        if (player.PlayerCombatState is not { } state || !await TryChange(context, player, reversed, source))
        {
            return;
        }

        FlipCount count = s_flips.GetOrCreateValue(state);
        count.Flips = count.Turn == state.TurnNumber ? count.Flips + 1 : 1;
        count.Turn = state.TurnNumber;
        count.Total++;
        RefreshHand(player);

        // The listeners are called here, in the order the game keeps them, so that every client does the same.
        foreach (SeijaPower listener in player.Creature.Powers.OfType<SeijaPower>().ToList())
        {
            await listener.OnFlipped(context, count.Flips);
        }

        foreach (SeijaRelic listener in player.Relics.OfType<SeijaRelic>().ToList())
        {
            await listener.OnFlipped(context, count.Flips);
        }
    }

    /// <summary>The player starts the combat Reversed: nobody turned over, so it is not a flip for any card, power or relic.</summary>
    public static async Task StartReversed(PlayerChoiceContext context, Player player)
    {
        if (await TryChange(context, player, reversed: true, source: null))
        {
            RefreshHand(player);
        }
    }

    private static async Task<bool> TryChange(PlayerChoiceContext context, Player player, bool reversed, CardModel? source)
    {
        if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead || IsReversed(player) == reversed)
        {
            return false;
        }

        if (reversed)
        {
            await PowerCmd.Apply<SeijaReversedPower>(context, player.Creature, 1m, player.Creature, source, silent: true);
        }
        else if (player.Creature.GetPower<SeijaReversedPower>() is { } power)
        {
            await PowerCmd.Remove(power);
        }

        return IsReversed(player) == reversed;
    }

    /// <summary>The cards in hand show their other face.</summary>
    public static void RefreshHand(Player player) => PileType.Hand.GetPile(player).InvokeContentsChanged();

    private sealed class FlipCount
    {
        public int Turn = -1;
        public int Flips;
        public int Total;
    }
}
