using MegaCrit.Sts2.Core.Commands.Builders;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Cards;

public abstract class KoishiCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : CardModel(cost, type, rarity, target)
{
    protected const string InstinctKey = "Instinct";

    public override bool GainsBlock => CanonicalVars.Any(v => v is BlockVar);

    public virtual bool EndsTurn => false;

    /// <summary>The second number of the card, added to its damage or its Block under a condition.</summary>
    protected DynamicVar Extra => DynamicVars[nameof(Extra)];

    /// <param name="bonus">Added to each hit.</param>
    protected async Task Attack(PlayerChoiceContext context, CardPlay play, int bonus = 0, int hits = 1)
    {
        AttackCommand attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue + bonus)
            .FromCard(this, play)
            .WithHitCount(hits)
            .WithHitFx("vfx/vfx_attack_slash");
        if (TargetType == TargetType.AllEnemies)
        {
            await attack.TargetingAllOpponents(CombatState!).Execute(context);
            return;
        }

        ArgumentNullException.ThrowIfNull(play.Target);
        await attack.Targeting(play.Target).Execute(context);
    }

    protected Task GainBlock(CardPlay play, int bonus = 0) =>
        CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue + bonus, DynamicVars.Block.Props, play);

    protected Task Draw(PlayerChoiceContext context, int count) => CardPileCmd.Draw(context, count, Owner);

    protected async Task Discard(PlayerChoiceContext context, int count)
    {
        CardSelectorPrefs prefs = new(CardSelectorPrefs.DiscardSelectionPrompt, count);
        await CardCmd.Discard(context, await CardSelectCmd.FromHandForDiscard(context, Owner, prefs, null, this));
    }

    protected void GainInstinct() => Instinct.Gain(Owner, DynamicVars[InstinctKey].IntValue);

    protected static DamageVar Damage(decimal amount) => new(amount, ValueProp.Move);

    protected static BlockVar Block(decimal amount) => new(amount, ValueProp.Move);

    protected static DynamicVar ExtraVar(decimal amount) => new(nameof(Extra), amount);

    protected static DynamicVar InstinctVar(decimal amount) => new(InstinctKey, amount);

    /// <summary>For the cards which mention the keyword without having it.</summary>
    protected static IHoverTip UnconsciousTip => HoverTipFactory.FromKeyword(Instinct.Unconscious);
}

/// <summary>A card its owner cannot play: it plays itself at the end of the turn, for Instinct. See <see cref="Instinct"/>.</summary>
public abstract class UnconsciousCard(int instinctCost, CardType type, CardRarity rarity, TargetType target)
    : KoishiCard(-1, type, rarity, target)
{
    private int _freeOnTurn;

    public virtual int InstinctCost => instinctCost;

    /// <summary>A cost of X takes all the Instinct left, and at least 1.</summary>
    public virtual bool HasInstinctCostX => false;

    public bool IsFreeThisTurn => IsMutable && Owner?.PlayerCombatState?.TurnNumber == _freeOnTurn;

    public void MakeFreeThisTurn()
    {
        AssertMutable();
        _freeOnTurn = Owner.PlayerCombatState!.TurnNumber;
    }

    /// <summary>The cost when its turn comes, from the Instinct left and the number of Unconscious cards already played this turn.</summary>
    public virtual int InstinctCostNow(int instinct, int played) => HasInstinctCostX ? Math.Max(1, instinct) : InstinctCost;

    /// <summary>Whether the card to its right loses its turn once this one is played.</summary>
    public virtual bool HoldsBackRightCard => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [Instinct.Unconscious];

    /// <summary>Whether the card to its left was played this turn, by the same sequence.</summary>
    protected bool LeftWasPlayed => Instinct.CurrentSequence(Owner)?.LeftWasPlayed(this) == true;
}
