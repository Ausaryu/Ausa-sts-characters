using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Hooks;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Powers;
using KoishiKomeiji.Relics;

namespace KoishiKomeiji.Rules;

/// <summary>An end of turn of a player: the energy it turned into Instinct, and the hand from left to right as it was then.</summary>
/// <remarks>A card leaves the hand before its effect, so its neighbors are only known from here.</remarks>
public sealed class InstinctSequence(int unspentEnergy, int instinct, IEnumerable<CardModel> hand)
{
    private readonly HashSet<CardModel> _played = [];

    private readonly List<CardModel> _unconscious = [.. hand.Where(Instinct.IsUnconscious)];

    public int UnspentEnergy => unspentEnergy;

    /// <summary>The Instinct not spent yet.</summary>
    public int Remaining { get; internal set; } = instinct;

    /// <summary>The hand at the start, then the cards which came during the sequence.</summary>
    public List<CardModel> Order { get; } = [.. hand];

    /// <summary>The rightmost card of the hand when the last card left it.</summary>
    public CardModel? Rightmost { get; internal set; }

    public bool IsRunning { get; internal set; } = true;

    /// <summary>How many cards of the order had their turn, played or not.</summary>
    internal int Tried { get; set; }

    /// <summary>The last card the sequence paid for, and the Instinct left just before.</summary>
    internal (CardModel Card, int Instinct)? LastPaid { get; set; }

    public CardModel? LeftOf(CardModel card)
    {
        int index = Order.IndexOf(card);
        return index > 0 ? Order[index - 1] : null;
    }

    public CardModel? RightOf(CardModel card) => AllRightOf(card).FirstOrDefault();

    public IEnumerable<CardModel> AllRightOf(CardModel card) =>
        Order.IndexOf(card) is >= 0 and int index ? Order.Skip(index + 1) : [];

    /// <summary>Whether the card to its left was played by this sequence.</summary>
    public bool LeftWasPlayed(CardModel card) => LeftOf(card) is { } left && _played.Contains(left);

    /// <summary>Whether no other card of the hand was Unconscious at the start.</summary>
    public bool IsOnlyUnconscious(CardModel card) => _unconscious.Count == 1 && _unconscious[0] == card;

    internal void NotePlayed(CardModel card) => _played.Add(card);
}

/// <summary>An Unconscious card of the hand if the turn ended now: its cost when its turn comes, and whether it would play itself.</summary>
public sealed record InstinctForecast(CardModel Card, int Cost, bool Plays);

/// <summary>At the end of the turn, Instinct plays the Unconscious cards of the hand, from left to right.</summary>
public static class Instinct
{
    // An enum has no room for a mod: a value outside the list, whose texts are keyed by its number in card_keywords.json.
    public const CardKeyword Unconscious = (CardKeyword)51400514;

    private static readonly ConditionalWeakTable<PlayerCombatState, State> s_states = [];

    /// <summary>The keyword makes the card, not its class: an effect can give it to an ordinary card, which then costs 0 Instinct.</summary>
    public static bool IsUnconscious(CardModel card) => card.Keywords.Contains(Unconscious);

    /// <summary>Null until the first end of turn of the combat.</summary>
    public static InstinctSequence? LastSequence(Player player) => StateOf(player).Sequence;

    /// <summary>Null while no sequence runs: a card played by another effect has no neighbor.</summary>
    public static InstinctSequence? CurrentSequence(Player player) => LastSequence(player) is { IsRunning: true } sequence ? sequence : null;

    /// <summary>During the sequence, the energy it took.</summary>
    public static int UnspentEnergy(Player player) => CurrentSequence(player)?.UnspentEnergy ?? player.PlayerCombatState!.Energy;

    /// <summary>What the player would have if the turn ended now.</summary>
    public static int Expected(Player player) =>
        1 + player.PlayerCombatState!.Energy + StateOf(player).Gained + player.Relics.OfType<KoishiBlueRose>().Sum(rose => rose.Instinct);

    /// <summary>The X of a card: what the sequence had when it paid for it. Played by another effect, it spends nothing.</summary>
    public static int XOf(CardModel card) => CurrentSequence(card.Owner) is not { } sequence ? Expected(card.Owner)
        : sequence.LastPaid is { } paid && paid.Card == card ? paid.Instinct
        : sequence.Remaining;

    /// <summary>Gives Instinct for this turn only, or to the sequence if it runs.</summary>
    public static void Gain(Player player, int amount)
    {
        if (CurrentSequence(player) is { } sequence)
        {
            sequence.Remaining += amount;
        }
        else
        {
            StateOf(player).Gained += amount;
        }

        // Nothing else tells the screen that the expected Instinct changed.
        PileType.Hand.GetPile(player).InvokeContentsChanged();
    }

    /// <summary>The Unconscious cards of the hand which still have their turn to come, as far as the hand can tell.</summary>
    public static List<InstinctForecast> Forecast(Player player)
    {
        InstinctSequence? sequence = CurrentSequence(player);
        int instinct = sequence?.Remaining ?? Expected(player), played = CardsPlayedThisTurn(player);
        IEnumerable<CardModel> cards = sequence?.Order.Skip(sequence.Tried) ?? PileType.Hand.GetPile(player).Cards;
        List<InstinctForecast> forecast = [];
        bool heldBack = false;
        foreach (CardModel card in cards)
        {
            bool plays = !heldBack;
            heldBack = false;
            if (card.Pile?.Type != PileType.Hand || !IsUnconscious(card))
            {
                continue;
            }

            int cost = CostNow(card, instinct, played);
            plays &= cost <= instinct;
            if (plays)
            {
                instinct -= cost;
                played++;
                heldBack = HoldsBackRightCard(card);
            }

            forecast.Add(new InstinctForecast(card, cost, plays));
        }

        return forecast;
    }

    /// <summary>How many Unconscious cards were played this turn before this play, or before the one it replays.</summary>
    public static int PlayedBefore(CardPlay play)
    {
        List<CardModel> cards = PlayedThisTurn(play.Player).Select(other => other.Card).ToList();
        return cards.Take(Math.Max(0, cards.LastIndexOf(play.Card))).Distinct().Count();
    }

    /// <summary>Whether this play, or the one it replays, is the first Unconscious card of the turn.</summary>
    public static bool IsFirstOfTurn(CardPlay play) => PlayedBefore(play) == 0;

    /// <summary>Whether this play made its card the Unconscious card number n of the turn. Once per turn: not for a replay.</summary>
    public static bool IsNthOfTurn(CardPlay play, int n)
    {
        List<CardModel> cards = PlayedThisTurn(play.Player).Select(other => other.Card).ToList();
        return play.IsFirstInSeries && cards.Count(card => card == play.Card) == 1 && cards.Distinct().ToList().IndexOf(play.Card) == n - 1;
    }

    /// <summary>Whether this play, or the one it replays, is the first Unconscious Attack of the turn.</summary>
    public static bool IsFirstAttackOfTurn(CardPlay play) =>
        PlayedThisTurn(play.Player).Where(other => other.Card.Type == CardType.Attack).ToList() is [var only] && only.Card == play.Card;

    /// <summary>How many Unconscious cards were played this turn.</summary>
    public static int CardsPlayedThisTurn(Player player) => PlayedThisTurn(player).Select(play => play.Card).Distinct().Count();

    public static bool WasPlayedThisTurn(CardModel card) => PlayedThisTurn(card.Owner).Any(play => play.Card == card);

    /// <summary>A random Unconscious card of the draw pile, null if it has none.</summary>
    public static CardModel? RandomInDrawPile(Player player) =>
        player.RunState.Rng.CombatCardSelection.NextItem(PileType.Draw.GetPile(player).Cards.Where(IsUnconscious).ToList());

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
        State state = StateOf(player);
        int instinct = Expected(player);
        state.Gained = 0;
        IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(player).Cards;
        // This also runs for the other characters of a multiplayer game, who keep their energy.
        if (player.Character is not Koishi && !hand.Any(IsUnconscious))
        {
            state.Sequence = null;
            return;
        }

        InstinctSequence sequence = new(player.PlayerCombatState!.Energy, instinct, hand);
        state.Sequence = sequence;
        try
        {
            await PlayerCmd.LoseEnergy(sequence.UnspentEnergy, player);
            await Play(context, player, sequence);
        }
        finally
        {
            sequence.IsRunning = false;
        }
    }

    private static async Task Play(PlayerChoiceContext context, Player player, InstinctSequence sequence)
    {
        bool skipped = false;
        // Each card is tried once, so that a card drawn again or a gain of Instinct cannot loop.
        while (sequence.Tried < sequence.Order.Count && !CombatManager.Instance.IsOverOrEnding && player.Creature.IsAlive)
        {
            CardModel card = sequence.Order[sequence.Tried++];
            if (card.Pile?.Type != PileType.Hand || !IsUnconscious(card))
            {
                continue;
            }

            int cost = CostNow(card, sequence.Remaining, CardsPlayedThisTurn(player));
            if (cost > sequence.Remaining)
            {
                if (!skipped && player.Creature.GetPower<KoishiOutOfSightPower>() is { } power)
                {
                    await power.OnFirstTooCostly();
                }

                skipped = true;
                continue;
            }

            sequence.LastPaid = (card, sequence.Remaining);
            sequence.Remaining -= cost;
            sequence.Rightmost = PileType.Hand.GetPile(player).Cards[^1];
            int before = PlayedThisTurn(player).Count();
            await CardCmd.AutoPlay(context, card, card.TargetType == TargetType.AnyEnemy ? Target(player) : null);
            // A card blocked by an effect leaves the hand without being played.
            if (PlayedThisTurn(player).Skip(before).Any(play => play.Card == card))
            {
                sequence.NotePlayed(card);
                if (HoldsBackRightCard(card) && sequence.Tried < sequence.Order.Count)
                {
                    sequence.Tried++;
                }
            }

            sequence.Order.AddRange(PileType.Hand.GetPile(player).Cards.Except(sequence.Order).ToList());
        }
    }

    private static int CostNow(CardModel card, int instinct, int played) =>
        card is not UnconsciousCard unconscious ? 0
        // Even free, a card with a cost of X does nothing without Instinct: it is skipped.
        : unconscious.IsFreeThisTurn && !(unconscious.HasInstinctCostX && instinct == 0) ? 0
        : unconscious.InstinctCostNow(instinct, played);

    private static bool HoldsBackRightCard(CardModel card) => card is UnconsciousCard { HoldsBackRightCard: true };

    /// <summary>The Unconscious cards played this turn, replays left out. Never by hand: such a play dates from before the card got the keyword.</summary>
    private static IEnumerable<CardPlay> PlayedThisTurn(Player player) =>
        CombatManager.Instance.History.CardPlaysStarted
            .Where(entry => entry.CardPlay is { IsFirstInSeries: true, IsAutoPlay: true }
                && entry.CardPlay.Player == player
                && entry.HappenedThisTurn(player.Creature.CombatState)
                && IsUnconscious(entry.CardPlay.Card))
            .Select(entry => entry.CardPlay);

    private static State StateOf(Player player) => s_states.GetOrCreateValue(player.PlayerCombatState!);

    private sealed class State
    {
        /// <summary>The Instinct given this turn by effects.</summary>
        public int Gained;

        public InstinctSequence? Sequence;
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

/// <summary>The player cannot play an Unconscious card.</summary>
/// <remarks>Not the Unplayable keyword: CardCmd.AutoPlay discards such a card instead of playing it.</remarks>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.CanPlay),
    new[] { typeof(UnplayableReason), typeof(AbstractModel) }, new[] { ArgumentType.Out, ArgumentType.Out })]
internal static class NoManualPlayPatch
{
    private static void Postfix(CardModel __instance, ref UnplayableReason reason, ref bool __result)
    {
        if (Instinct.IsUnconscious(__instance))
        {
            reason |= UnplayableReason.BlockedByCardLogic;
            __result = false;
        }
    }
}
