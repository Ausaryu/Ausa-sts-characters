using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Models.Powers;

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

    protected static DamageVar Damage(decimal amount) => new(amount, ValueProp.Move);

    protected static BlockVar Block(decimal amount) => new(amount, ValueProp.Move);
}
