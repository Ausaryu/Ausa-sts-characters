using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Powers;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Relics;

public sealed class KoishiClosedThirdEye : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    // Before the first hand is drawn, or the draw could leave no such card in the pile.
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner || player.PlayerCombatState is not { TurnNumber: 1 })
        {
            return;
        }

        if (Instinct.RandomInDrawPile(player) is { } card)
        {
            Flash();
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}

/// <summary>What Touch of Orobas makes of the starter relic.</summary>
public sealed class KoishiDreamingThirdEye : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2), new DynamicVar("Instinct", 2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner || player.PlayerCombatState is not { TurnNumber: 1 })
        {
            return;
        }

        Flash();
        Instinct.Gain(player, DynamicVars["Instinct"].IntValue);
        for (int i = 0; i < DynamicVars.Cards.IntValue && Instinct.RandomInDrawPile(player) is { } card; i++)
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}

public sealed class KoishiRibbonedHat : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3), new BlockVar(4, ValueProp.Unpowered)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromKeyword(Instinct.Unconscious), HoverTipFactory.Static(StaticHoverTip.Block)];

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner.Creature) && Instinct.CardsPlayedThisTurn(Owner) >= DynamicVars.Cards.IntValue)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null);
        }
    }
}

/// <summary>Counts the Unconscious cards played, from one combat to the next. Replays count, as for the game's own counters.</summary>
public sealed class KoishiBorrowedPhone : RelicModel
{
    private const string PlaysKey = "Plays";

    private int _cardsPlayed;

    private bool _isActivating;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override bool ShowCounter => true;

    public override int DisplayAmount => _isActivating ? Plays : CardsPlayed;

    [SavedProperty]
    public int CardsPlayed
    {
        get => _cardsPlayed;
        set
        {
            AssertMutable();
            _cardsPlayed = value;
            UpdateDisplay();
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PlaysKey, 10), new CardsVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    private int Plays => DynamicVars[PlaysKey].IntValue;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner || !Instinct.IsUnconscious(cardPlay.Card))
        {
            return;
        }

        CardsPlayed = (CardsPlayed + 1) % Plays;
        if (CardsPlayed == 0)
        {
            _ = TaskHelper.RunSafely(ShowActivation());
            await PowerCmd.Apply<DrawCardsNextTurnPower>(
                choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, null);
        }
    }

    private async Task ShowActivation()
    {
        _isActivating = true;
        UpdateDisplay();
        Flash();
        await Cmd.Wait(1f);
        _isActivating = false;
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        Status = !_isActivating && CardsPlayed == Plays - 1 ? RelicStatus.Active : RelicStatus.Normal;
        InvokeDisplayAmountChanged();
    }
}

public sealed class KoishiEmptyTeacup : RelicModel
{
    private bool _usedThisCombat;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12, ValueProp.Unpowered)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    private bool UsedThisCombat
    {
        get => _usedThisCombat;
        set
        {
            AssertMutable();
            _usedThisCombat = value;
        }
    }

    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || UsedThisCombat || SpentEnergyThisTurn)
        {
            return;
        }

        UsedThisCombat = true;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        UsedThisCombat = false;
        return Task.CompletedTask;
    }

    private bool SpentEnergyThisTurn => CombatManager.Instance.History.Entries.OfType<EnergySpentEntry>()
        .Any(entry => entry.Amount > 0 && entry.Actor == Owner.Creature && entry.HappenedThisTurn(Owner.Creature.CombatState));
}

/// <summary>Its Instinct is part of <see cref="Instinct.Expected"/>.</summary>
public sealed class KoishiBlueRose : RelicModel
{
    private const string InstinctKey = "Instinct";

    public override RelicRarity Rarity => RelicRarity.Rare;

    public int Instinct => DynamicVars[InstinctKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(InstinctKey, 1)];

    public override Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner)
        {
            Flash();
        }

        return Task.CompletedTask;
    }
}

/// <summary>The cost is the one on the card: a card made cheaper does not count.</summary>
public sealed class KoishiPebbleJar : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(2, ValueProp.Unpowered)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    public override decimal ModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, CardPlay? cardPlay) =>
        dealer == Owner.Creature
            && props.IsPoweredAttack()
            && card is { Type: CardType.Attack }
            && Instinct.IsUnconscious(card)
            && card is not UnconsciousCard { InstinctCost: > 0 }
            ? DynamicVars.Damage.BaseValue
            : 0;
}

/// <summary>Only the first hit, or a card with many hits would gain far more than the others.</summary>
public sealed class KoishiRibbonKnot : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Unpowered)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    public override decimal ModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, CardPlay? cardPlay) =>
        dealer == Owner.Creature
            && props.IsPoweredAttack()
            && cardPlay is not null
            && cardPlay.Card == card
            && Instinct.IsUnconscious(cardPlay.Card)
            && Instinct.IsFirstAttackOfTurn(cardPlay)
            && !HasAlreadyHit(cardPlay, target)
            ? DynamicVars.Damage.BaseValue
            : 0;

    /// <summary>A hit on all enemies is one hit for each of them.</summary>
    private static bool HasAlreadyHit(CardPlay play, Creature? target) =>
        CombatManager.Instance.History.Entries.Reverse()
            .TakeWhile(entry => entry is not CardPlayStartedEntry started || started.CardPlay != play)
            .OfType<DamageReceivedEntry>()
            .Any(entry => entry.CardSource == play.Card && (play.Card.TargetType != TargetType.AllEnemies || entry.Receiver == target));
}

public sealed class KoishiFamilyPortrait : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Shop;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    // Once the first hand is drawn: the choice is made among what it left.
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || player.PlayerCombatState is not { TurnNumber: 1 })
        {
            return;
        }

        CardPile pile = PileType.Draw.GetPile(player);
        if (!pile.Cards.Any(Instinct.IsUnconscious))
        {
            return;
        }

        Flash();
        CardSelectorPrefs prefs = new(SelectionScreenPrompt, 1);
        foreach (CardModel card in (await CardSelectCmd.FromCombatPile(choiceContext, pile, player, prefs, Instinct.IsUnconscious)).ToList())
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}
