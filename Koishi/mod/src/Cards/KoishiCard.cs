using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Cards;

public abstract class KoishiCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : CardModel(cost, type, rarity, target)
{
    public override bool GainsBlock => CanonicalVars.Any(v => v is BlockVar);

    protected async Task Attack(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .WithHitFx("vfx/vfx_attack_slash")
            .Targeting(play.Target)
            .Execute(context);
    }

    protected Task GainBlock(CardPlay play) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

    protected static DamageVar Damage(decimal amount) => new(amount, ValueProp.Move);

    protected static BlockVar Block(decimal amount) => new(amount, ValueProp.Move);
}

/// <summary>A card its owner cannot play: it plays itself at the end of the turn, for Instinct. See <see cref="Instinct"/>.</summary>
public abstract class UnconsciousCard(int instinctCost, CardType type, CardRarity rarity, TargetType target)
    : KoishiCard(-1, type, rarity, target)
{
    public int InstinctCost => instinctCost;

    /// <summary>The cost when its turn comes, from the Instinct left and the number of Unconscious cards already played this turn.</summary>
    public virtual int InstinctCostNow(int instinct, int played) => InstinctCost;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [Instinct.Unconscious];

    // Not the Unplayable keyword: CardCmd.AutoPlay discards such a card instead of playing it.
    protected override bool IsPlayable => false;
}
