using SeijaKijin.Rules;
using MegaCrit.Sts2.Core.Commands.Builders;

namespace SeijaKijin.Cards;

public abstract class SeijaCard(int cost, CardType type, CardRarity rarity, TargetType target, Term terms = Term.None)
    : CardModel(cost, type, rarity, target)
{
    protected const string Slash = "vfx/vfx_attack_slash";
    protected const string Blunt = "vfx/vfx_attack_blunt";
    protected const string HeavyBlunt = "vfx/vfx_heavy_blunt";

    public override bool GainsBlock => CanonicalVars.Any(v => v is BlockVar or CalculatedBlockVar);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        .. Terms.HoverTips(terms),
        .. CanonicalVars.OfType<PowerVar<WeakPower>>().Select(_ => HoverTipFactory.FromPower<WeakPower>()),
        .. CanonicalVars.OfType<PowerVar<VulnerablePower>>().Select(_ => HoverTipFactory.FromPower<VulnerablePower>()),
    ];

    protected Task Attack(PlayerChoiceContext context, CardPlay play, string vfx = Slash, int hits = 1) =>
        Execute(DamageCmd.Attack(DynamicVars.Damage.BaseValue), context, play, vfx, hits);

    protected Task AttackCalculated(PlayerChoiceContext context, CardPlay play, string vfx = Slash) =>
        Execute(DamageCmd.Attack(DynamicVars.CalculatedDamage), context, play, vfx, 1);

    private async Task Execute(AttackCommand attack, PlayerChoiceContext context, CardPlay play, string vfx, int hits)
    {
        attack = attack.FromCard(this, play).WithHitCount(hits).WithHitFx(vfx);
        if (TargetType == TargetType.AllEnemies)
        {
            await attack.TargetingAllOpponents(CombatState!).Execute(context);
            return;
        }

        ArgumentNullException.ThrowIfNull(play.Target);
        // The second face of a card may come after the first one killed the enemy.
        if (play.Target.IsAlive)
        {
            await attack.Targeting(play.Target).Execute(context);
        }
    }

    protected Task GainBlock(CardPlay play) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

    protected Task GainCalculatedBlock(CardPlay play) => CreatureCmd.GainBlock(
        Owner.Creature, DynamicVars.CalculatedBlock.Calculate(play.Target), DynamicVars.CalculatedBlock.Props, play);

    protected Task Draw(PlayerChoiceContext context) => CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner);

    protected Task Cast() => CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);

    protected async Task Gain<TPower>(PlayerChoiceContext context)
        where TPower : PowerModel
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<TPower>(context, Owner.Creature, DynamicVars[typeof(TPower).Name].BaseValue, Owner.Creature, this);
    }

    protected Task Inflict<TPower>(PlayerChoiceContext context, Creature target)
        where TPower : PowerModel =>
        target.IsAlive
            ? PowerCmd.Apply<TPower>(context, target, DynamicVars[typeof(TPower).Name].BaseValue, Owner.Creature, this)
            : Task.CompletedTask;

    /// <summary>Whether the enemy has more HP than the owner of the card.</summary>
    protected static bool IsStronger(CardModel card, Creature? target) =>
        card.IsMutable && target is not null && card.Owner is { } owner && target.CurrentHp > owner.Creature.CurrentHp;

    protected Task TakeFromBottom(PlayerChoiceContext context, int count) => DrawPile.TakeFromBottom(context, Owner, count);

    protected async Task InflictAll<TPower>(PlayerChoiceContext context)
        where TPower : PowerModel
    {
        foreach (Creature enemy in CombatState!.HittableEnemies.ToList())
        {
            await Inflict<TPower>(context, enemy);
        }
    }

    /// <summary>Moves Strength from the enemy to the owner. Artifact may keep it.</summary>
    protected async Task StealStrength(PlayerChoiceContext context, Creature target, int amount)
    {
        if (amount <= 0 || target.IsDead)
        {
            return;
        }

        int before = target.GetPowerAmount<StrengthPower>();
        await PowerCmd.Apply<StrengthPower>(context, target, -amount, Owner.Creature, this);
        if (before - target.GetPowerAmount<StrengthPower>() is > 0 and int taken)
        {
            await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, taken, Owner.Creature, this);
        }
    }

    /// <summary>What the card costs now, without the discounts of powers. Zero for a card which costs X or cannot be played.</summary>
    internal static int Rank(CardModel card) =>
        card.EnergyCost.CostsX ? 0 : Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.Local));

    internal static bool HasRank(CardModel card) => !card.EnergyCost.CostsX && card.EnergyCost.Canonical >= 0;

    internal static void SetRank(CardModel card, int cost)
    {
        card.EnergyCost.SetThisTurnOrUntilPlayed(cost);
        card.InvokeEnergyCostChanged();
    }

    /// <summary>The other cards in the hand of its owner, none for a card shown outside a combat.</summary>
    protected static IEnumerable<CardModel> OtherCardsInHand(CardModel card) =>
        card.IsMutable && card.Owner?.PlayerCombatState is not null
            ? PileType.Hand.GetPile(card.Owner).Cards.Where(other => other != card)
            : [];

    protected static DamageVar Damage(decimal amount) => new(amount, ValueProp.Move);

    protected static BlockVar Block(decimal amount) => new(amount, ValueProp.Move);
}
