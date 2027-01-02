using System.Runtime.CompilerServices;
using KasenIbaraki.Relics;
using MegaCrit.Sts2.Core.Combat.History.Entries;

namespace KasenIbaraki.Rules;

/// <summary>
/// The Vow of a player: a limit for the current turn, counted from its start. Kept at the end of the turn, it gives its reward and
/// one <see cref="KasenTirelessPower"/>. Broken, by a card or by another Vow, it is a Lapse.
/// </summary>
public static class Vows
{
    private static readonly ConditionalWeakTable<PlayerCombatState, Record> s_records = new();

    public static KasenVow? Current(Player player) => player.Creature.Powers.OfType<KasenVow>().FirstOrDefault();

    /// <summary>In the whole fight. Only the pictures of the fight look at it.</summary>
    public static int LapsesOf(Player player) =>
        player.PlayerCombatState is { } state && s_records.TryGetValue(state, out Record? record) ? record.Lapses : 0;

    public static bool IsUnderVow(CardModel card) => card.IsMutable && card.Owner is { } owner && Current(owner) is not null;

    public static bool LapsedThisTurn(CardModel card) =>
        RecordOf(card) is { } record && record.LapseTurn == card.Owner.PlayerCombatState!.TurnNumber;

    public static bool KeptLastTurn(CardModel card) =>
        RecordOf(card) is { } record && record.KeptTurn == card.Owner.PlayerCombatState!.TurnNumber - 1;

    /// <summary>The cards the player finished playing this turn, without those which took a Vow.</summary>
    public static IEnumerable<CardModel> PlayedThisTurn(Player player) =>
        CombatManager.Instance.History.CardPlaysFinished
            .Where(entry => entry.CardPlay.IsFirstInSeries && entry.Actor == player.Creature && entry.HappenedThisTurn(player.Creature.CombatState))
            .Select(entry => entry.CardPlay.Card)
            .Where(card => card is not Cards.IVowCard);

    public static async Task Take<TVow>(PlayerChoiceContext context, Player player, int reward, CardModel source)
        where TVow : KasenVow
    {
        await Break(context, player);
        await PowerCmd.Apply<TVow>(context, player.Creature, reward, player.Creature, source);
        if (Current(player) is { IsBroken: true })
        {
            await Break(context, player);
        }
    }

    /// <summary>Returns false if the player had no Vow to break.</summary>
    public static async Task<bool> Break(PlayerChoiceContext context, Player player)
    {
        if (Current(player) is not { } vow || player.PlayerCombatState is not { } state)
        {
            return false;
        }

        await PowerCmd.Remove(vow);
        Record record = s_records.GetOrCreateValue(state);
        record.LapseTurn = state.TurnNumber;
        record.Lapses++;

        // Called here, in the order the game keeps them, so that every client does the same.
        foreach (KasenPower listener in player.Creature.Powers.OfType<KasenPower>().ToList())
        {
            await listener.OnLapse(context);
        }

        foreach (KasenRelic listener in player.Relics.OfType<KasenRelic>().ToList())
        {
            await listener.OnLapse(context);
        }

        return true;
    }

    internal static async Task Keep(PlayerChoiceContext context, Player player, KasenVow vow)
    {
        PlayerCombatState state = player.PlayerCombatState!;
        await vow.Reward(context);
        await PowerCmd.Remove(vow);
        s_records.GetOrCreateValue(state).KeptTurn = state.TurnNumber;
        await PowerCmd.Apply<KasenTirelessPower>(context, player.Creature, 1, player.Creature, null);
        foreach (KasenPower listener in player.Creature.Powers.OfType<KasenPower>().ToList())
        {
            await listener.OnVowKept(context);
        }

        foreach (KasenRelic listener in player.Relics.OfType<KasenRelic>().ToList())
        {
            await listener.OnVowKept(context);
        }
    }

    private static Record? RecordOf(CardModel card) =>
        card.IsMutable && card.Owner?.PlayerCombatState is { } state && s_records.TryGetValue(state, out Record? record) ? record : null;

    private sealed class Record
    {
        public int LapseTurn = -1;
        public int KeptTurn = -1;
        public int Lapses;
    }
}
