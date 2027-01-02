using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Hooks;
using KoishiKomeiji.Cards;

namespace KoishiKomeiji.Rules;

/// <summary>The last end of turn of a player: the energy it turned into Instinct, and the hand from left to right.</summary>
/// <remarks>A card leaves the hand before its effect, so its neighbors are only known from here.</remarks>
public sealed record InstinctSequence(int UnspentEnergy, List<CardModel> Order);

/// <summary>At the end of the turn, Instinct plays the Unconscious cards of the hand, from left to right.</summary>
public static class Instinct
{
    // An enum has no room for a mod: a value outside the list, whose texts are keyed by its number in card_keywords.json.
    public const CardKeyword Unconscious = (CardKeyword)51400514;

    private static readonly ConditionalWeakTable<PlayerCombatState, InstinctSequence> s_sequences = [];

    /// <summary>Null until the first end of turn of the combat.</summary>
    public static InstinctSequence? LastSequence(Player player) =>
        s_sequences.TryGetValue(player.PlayerCombatState!, out InstinctSequence? sequence) ? sequence : null;

    /// <summary>What the player would have if the turn ended now.</summary>
    public static int Expected(Player player) => 1 + player.PlayerCombatState!.Energy;

    /// <summary>The cards that would play themselves if the turn ended now, as far as the hand can tell.</summary>
    public static List<UnconsciousCard> Planned(Player player)
    {
        int instinct = Expected(player), played = CardsPlayedThisTurn(player);
        List<UnconsciousCard> planned = [];
        foreach (UnconsciousCard card in PileType.Hand.GetPile(player).Cards.OfType<UnconsciousCard>())
        {
            int cost = card.InstinctCostNow(instinct, played + planned.Count);
            if (cost <= instinct)
            {
                instinct -= cost;
                planned.Add(card);
            }
        }

        return planned;
    }

    /// <summary>Whether this play, or the one it replays, is the first Unconscious card of the turn.</summary>
    public static bool IsFirstOfTurn(CardPlay play)
    {
        List<CardPlay> plays = PlayedThisTurn(play.Player).ToList();
        return ReferenceEquals(plays.FirstOrDefault(), plays.LastOrDefault(other => other.Card == play.Card));
    }

    private static int CardsPlayedThisTurn(Player player) => PlayedThisTurn(player).Select(play => play.Card).Distinct().Count();

    /// <summary>The Unconscious cards played this turn, replays left out.</summary>
    private static IEnumerable<CardPlay> PlayedThisTurn(Player player) =>
        CombatManager.Instance.History.CardPlaysStarted
            .Where(entry => entry.CardPlay is { IsFirstInSeries: true, Card: UnconsciousCard }
                && entry.CardPlay.Player == player
                && entry.HappenedThisTurn(player.Creature.CombatState))
            .Select(entry => entry.CardPlay);

    /// <summary>The last enemy the player aimed an Attack at, or the leftmost one on screen if it is dead or there is none.</summary>
    public static Creature? Target(Player player)
    {
        IReadOnlyList<Creature> enemies = player.Creature.CombatState!.HittableEnemies;
        Creature? aimed = CombatManager.Instance.History.CardPlaysStarted
            .LastOrDefault(entry => entry.CardPlay is { IsAutoPlay: false, Target: not null, Card.Type: CardType.Attack }
                && entry.CardPlay.Player == player
                && entry.CardPlay.Target.Side == CombatSide.Enemy)
            ?.CardPlay.Target;
        return aimed is not null && enemies.Contains(aimed)
            ? aimed
            : enemies.MinBy(enemy => enemy.GetCreatureNode()?.GlobalPosition.X ?? 0);
    }

    public static async Task PlayHand(PlayerChoiceContext context, Player player)
    {
        IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(player).Cards;
        // This also runs for the other characters of a multiplayer game, who keep their energy.
        if (player.Character is not Koishi && !hand.OfType<UnconsciousCard>().Any())
        {
            return;
        }

        int instinct = Expected(player);
        InstinctSequence sequence = new(player.PlayerCombatState!.Energy, hand.ToList());
        s_sequences.AddOrUpdate(player.PlayerCombatState, sequence);
        await PlayerCmd.LoseEnergy(sequence.UnspentEnergy, player);

        // Each card is tried once, so that a card drawn again or a gain of Instinct cannot loop.
        for (int i = 0; i < sequence.Order.Count && !CombatManager.Instance.IsOverOrEnding && player.Creature.IsAlive; i++)
        {
            if (sequence.Order[i] is not UnconsciousCard { Pile.Type: PileType.Hand } card)
            {
                continue;
            }

            int cost = card.InstinctCostNow(instinct, CardsPlayedThisTurn(player));
            if (cost > instinct)
            {
                continue;
            }

            instinct -= cost;
            await CardCmd.AutoPlay(context, card, Target(player));
            sequence.Order.AddRange(PileType.Hand.GetPile(player).Cards.Except(sequence.Order).ToList());
        }
    }
}

/// <summary>The last moment of the turn where the game plays cards by itself: before Ethereal cards, and before the hand is discarded.</summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterAutoPostPlayPhaseEntered))]
internal static class EndOfTurnPatch
{
    private static void Postfix(HookPlayerChoiceContext playerChoiceContext, Player player, ref Task __result)
    {
        __result = Then(__result, playerChoiceContext, player);
    }

    private static async Task Then(Task hooks, PlayerChoiceContext context, Player player)
    {
        await hooks;
        await Instinct.PlayHand(context, player);
    }
}
