using MegaCrit.Sts2.Core.Entities.Powers;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Core;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Powers;

public abstract class KoishiPower(bool aboutUnconscious = false) : PowerModel, IVisualFallback
{
    private const string Suffix = "_POWER";

    /// <summary>The icon has the name of the card.</summary>
    public string FallbackVisualEntry => Id.Entry[..^Suffix.Length];

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        aboutUnconscious ? [HoverTipFactory.FromKeyword(Instinct.Unconscious)] : [];

    protected Task GainBlock()
    {
        Flash();
        return CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }

    protected Task GainStrength(PlayerChoiceContext context)
    {
        Flash();
        return PowerCmd.Apply<StrengthPower>(context, Owner, Amount, Owner, null);
    }

    protected Task DamageAllEnemies(PlayerChoiceContext context)
    {
        Flash();
        return CreatureCmd.Damage(context, CombatState.HittableEnemies, Amount, ValueProp.Unpowered, Owner);
    }
}

public sealed class KoishiEmptyMindPower : KoishiPower
{
    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player && Instinct.UnspentEnergy(player) >= 2)
        {
            await GainBlock();
        }
    }
}

public sealed class KoishiEarthSpiritsPalacePower() : KoishiPower(aboutUnconscious: true)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player && Instinct.IsUnconscious(cardPlay.Card))
        {
            await GainBlock();
        }
    }
}

public sealed class KoishiSecretGardenPower : KoishiPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<KoishiPebbles>(), HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            Flash();
            await KoishiPebbles.AddToHand(player, Amount, upgraded: false);
        }
    }
}

public sealed class KoishiButterflyMindPower : KoishiPower
{
    public override decimal ModifyHandDraw(Player player, decimal count) => player == Owner.Player ? count + Amount : count;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await HandOrder.ChooseToFarLeft(choiceContext, player, SelectionScreenPrompt, Amount);
        }
    }
}

public sealed class KoishiTrainOfThoughtPower() : KoishiPower(aboutUnconscious: true)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player && Instinct.IsNthOfTurn(cardPlay, 3))
        {
            await DamageAllEnemies(choiceContext);
        }
    }
}

public sealed class KoishiEmbersOfLovePower() : KoishiPower(aboutUnconscious: true)
{
    public override decimal ModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() && card is { Type: CardType.Attack } && Instinct.IsUnconscious(card) ? Amount : 0;
}

public sealed class KoishiNonchalancePower : KoishiPower
{
    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player && Instinct.UnspentEnergy(player) >= 2)
        {
            Flash();
            await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, Owner, Amount, Owner, null);
        }
    }
}

public sealed class KoishiOutOfSightPower() : KoishiPower(aboutUnconscious: true)
{
    /// <summary>The sequence of its owner just skipped its first card which costs too much.</summary>
    public Task OnFirstTooCostly() => GainBlock();
}

public sealed class KoishiMaryCallsPower : KoishiPower
{
    // Each copy grows from its own damage.
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    public DynamicVar Increase => DynamicVars[nameof(Increase)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(nameof(Increase), 2)];

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner))
        {
            return;
        }

        Flash();
        if (Instinct.Target(Owner.Player!) is { } target)
        {
            await CreatureCmd.Damage(choiceContext, target, Amount, ValueProp.Unpowered, Owner);
        }

        SetAmount(Amount + Increase.IntValue);
    }
}

/// <summary>Brings one card back on the next turn.</summary>
public sealed class KoishiHomingPebblePower : KoishiPower
{
    public override PowerStackType StackType => PowerStackType.Single;

    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    public CardModel? Card { get; set; }

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<KoishiHomingPebble>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }

        if (Card is { Pile.Type: PileType.Draw or PileType.Discard })
        {
            Flash();
            await CardPileCmd.Add(Card, PileType.Hand);
        }

        await PowerCmd.Remove(this);
    }
}

/// <summary>Plays the first Unconscious cards of each turn once more: one card for each copy of the power, never twice the same.</summary>
public sealed class KoishiEchoOfTheIdPower() : KoishiPower(aboutUnconscious: true)
{
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner
            && Instinct.IsUnconscious(card)
            && !Instinct.WasPlayedThisTurn(card)
            && Instinct.CardsPlayedThisTurn(card.Owner) < Amount
            ? playCount + 1
            : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        Flash();
        return Task.CompletedTask;
    }
}

public sealed class KoishiBrambleSwarmPower() : KoishiPower(aboutUnconscious: true)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player && Instinct.IsUnconscious(cardPlay.Card))
        {
            await DamageAllEnemies(choiceContext);
        }
    }
}

public sealed class KoishiLoveOfEmbersPower : KoishiPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player && Instinct.UnspentEnergy(player) >= 2)
        {
            await GainStrength(choiceContext);
        }
    }
}

/// <summary>The Unconscious cards left in the hand by the sequence stay there.</summary>
public sealed class KoishiFixationPower() : KoishiPower(aboutUnconscious: true)
{
    public override PowerStackType StackType => PowerStackType.Single;

    public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner)
            && PileType.Hand.GetPile(Owner.Player!).Cards.Where(Instinct.IsUnconscious).ToList() is { Count: > 0 } cards)
        {
            Flash();
            cards.ForEach(CardCmd.ApplySingleTurnRetain);
        }

        return Task.CompletedTask;
    }
}

public sealed class KoishiOverflowPower : KoishiPower
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner) && Instinct.LastSequence(Owner.Player!) is { Remaining: > 0 and int instinct })
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, Amount * instinct, ValueProp.Unpowered, null);
        }
    }
}

public sealed class KoishiFullBloomPower() : KoishiPower(aboutUnconscious: true)
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner) && Instinct.CardsPlayedThisTurn(Owner.Player!) >= 4)
        {
            await GainStrength(choiceContext);
        }
    }
}

public sealed class KoishiHartmannsYoukaiGirlPower() : KoishiPower(aboutUnconscious: true)
{
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
        {
            return;
        }

        for (int i = 0; i < Amount && Instinct.RandomInDrawPile(player) is { } card; i++)
        {
            Flash();
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}

public sealed class KoishiDominoEffectPower() : KoishiPower(aboutUnconscious: true)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player
            && cardPlay.IsFirstInSeries
            && Instinct.IsUnconscious(cardPlay.Card)
            && Instinct.CurrentSequence(cardPlay.Player)?.LeftWasPlayed(cardPlay.Card) == true
            && Instinct.Target(cardPlay.Player) is { } target)
        {
            Flash();
            await CreatureCmd.Damage(choiceContext, target, Amount, ValueProp.Unpowered, Owner);
        }
    }
}

public sealed class KoishiSilentMindPower : KoishiPower
{
    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player && Instinct.UnspentEnergy(player) >= 3)
        {
            await DamageAllEnemies(choiceContext);
        }
    }
}

public sealed class KoishiHatTrickPower : KoishiPower
{
    private int _lastTurn;

    /// <summary>An effect just moved a card within the hand of its owner.</summary>
    public async Task OnCardMoved()
    {
        int turn = Owner.Player!.PlayerCombatState!.TurnNumber;
        if (_lastTurn != turn)
        {
            _lastTurn = turn;
            await GainBlock();
        }
    }
}

public sealed class KoishiUnconsciousFormPower() : KoishiPower(aboutUnconscious: true)
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player && cardPlay.IsFirstInSeries && Instinct.IsUnconscious(cardPlay.Card))
        {
            Flash();
            await PowerCmd.Apply<KoishiUnconsciousStrengthPower>(choiceContext, Owner, Amount, Owner, null);
        }
    }
}

/// <summary>The Strength of <see cref="KoishiUnconsciousForm"/>, until the end of the turn.</summary>
public sealed class KoishiUnconsciousStrengthPower : TemporaryStrengthPower, IVisualFallback
{
    public string FallbackVisualEntry => OriginModel.Id.Entry;

    public override AbstractModel OriginModel => ModelDb.Card<KoishiUnconsciousForm>();
}

/// <summary>The Strength an enemy loses until the end of its turn.</summary>
public sealed class KoishiPerfectMindControlPower : TemporaryStrengthPower, IVisualFallback
{
    public string FallbackVisualEntry => OriginModel.Id.Entry;

    public override AbstractModel OriginModel => ModelDb.Card<KoishiPerfectMindControl>();

    protected override bool IsPositive => false;
}

/// <summary>The next Unconscious cards of this turn are played once more.</summary>
public sealed class KoishiIdElixirPower() : KoishiPower(aboutUnconscious: true)
{
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner && Instinct.IsUnconscious(card) ? playCount + 1 : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card) => PowerCmd.Decrement(this);

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
