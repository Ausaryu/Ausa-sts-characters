using KasenIbaraki.Rules;
using MegaCrit.Sts2.Core.Commands.Builders;

namespace KasenIbaraki.Cards;

/// <summary>A card which takes a Vow. It never counts against the Vow.</summary>
public interface IVowCard;

public abstract class KasenCard(int cost, CardType type, CardRarity rarity, TargetType target, Term terms = Term.None)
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

    protected Task Attack(PlayerChoiceContext context, CardPlay play, string vfx = Blunt, int hits = 1) =>
        Execute(DamageCmd.Attack(DynamicVars.Damage.BaseValue), context, play, vfx, hits);

    protected Task AttackCalculated(PlayerChoiceContext context, CardPlay play, string vfx = Blunt) =>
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
        await attack.Targeting(play.Target).Execute(context);
    }

    protected Task GainBlock(CardPlay play) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

    protected Task GainCalculatedBlock(CardPlay play) => CreatureCmd.GainBlock(
        Owner.Creature, DynamicVars.CalculatedBlock.Calculate(play.Target), DynamicVars.CalculatedBlock.Props, play);

    protected Task Draw(PlayerChoiceContext context) => CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner);

    protected Task GainEnergy() => PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);

    protected Task Heal() => CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);

    /// <summary>As much as the variable of the same name says.</summary>
    protected Task Gain<TPower>(PlayerChoiceContext context)
        where TPower : PowerModel =>
        PowerCmd.Apply<TPower>(context, Owner.Creature, DynamicVars[typeof(TPower).Name].BaseValue, Owner.Creature, this);

    protected Task Inflict<TPower>(PlayerChoiceContext context, Creature target)
        where TPower : PowerModel =>
        target.IsAlive
            ? PowerCmd.Apply<TPower>(context, target, DynamicVars[typeof(TPower).Name].BaseValue, Owner.Creature, this)
            : Task.CompletedTask;

    protected async Task InflictAll<TPower>(PlayerChoiceContext context)
        where TPower : PowerModel
    {
        foreach (Creature enemy in CombatState!.HittableEnemies.ToList())
        {
            await Inflict<TPower>(context, enemy);
        }
    }

    protected Task Order(PlayerChoiceContext context) => Pack.Order(context, Owner, this);

    protected Task Hold(PlayerChoiceContext context, CardPlay play) => Arm.Hold(context, Owner, play.Target!, DynamicVars["Grip"].IntValue, this);

    protected Task Tighten(PlayerChoiceContext context) => Arm.Tighten(context, Owner, DynamicVars["Grip"].IntValue, this);

    protected Task TakeVow<TVow>(PlayerChoiceContext context)
        where TVow : KasenVow => Vows.Take<TVow>(context, Owner, DynamicVars["Reward"].IntValue, this);

    protected static DamageVar Damage(decimal amount) => new(amount, ValueProp.Move);

    protected static BlockVar Block(decimal amount) => new(amount, ValueProp.Move);

    protected static IntVar Grip(int amount) => new("Grip", amount);

    protected static IntVar Reward(int amount) => new("Reward", amount);

    protected static PowerVar<WeakPower> Weak(int amount) => new(amount);

    protected static PowerVar<VulnerablePower> Vulnerable(int amount) => new(amount);

    /// <summary>Damage of <paramref name="start"/>, plus <paramref name="extra"/> times what the function counts.</summary>
    protected static DynamicVar[] DamagePlus(int start, int extra, Func<CardModel, int> count) =>
    [
        new CalculationBaseVar(start), new ExtraDamageVar(extra),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => count(card)),
    ];

    protected static DynamicVar[] BlockPlus(int start, int extra, Func<CardModel, int> count) =>
    [
        new CalculationBaseVar(start), new CalculationExtraVar(extra),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier((card, _) => count(card)),
    ];

    protected void Upgrade(string variable, decimal by) => DynamicVars[variable].UpgradeValueBy(by);
}
