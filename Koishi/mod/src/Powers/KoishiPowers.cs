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
            Flash();
            await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies, Amount, ValueProp.Unpowered, Owner);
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
