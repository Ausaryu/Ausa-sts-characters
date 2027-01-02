using Godot;
using KasenIbaraki.Cards;
using KasenIbaraki.Rules;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace KasenIbaraki.Potions;

public abstract class KasenPotion(PotionRarity rarity, TargetType target, Term terms) : PotionModel
{
    public override PotionRarity Rarity => rarity;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => target;

    public override IEnumerable<IHoverTip> ExtraHoverTips => Terms.HoverTips(terms);

    protected static void Splash(Creature creature, string color) =>
        NCombatRoom.Instance?.PlaySplashVfx(creature, new Color(color));
}

public sealed class KasenBeastTonic() : KasenPotion(PotionRarity.Common, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenTirelessPower>(2)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        Splash(Owner.Creature, "d98a2b");
        Pack.Rest(Owner);
        await PowerCmd.Apply<KasenTirelessPower>(
            choiceContext, Owner.Creature, DynamicVars["KasenTirelessPower"].BaseValue, Owner.Creature, null);
    }
}

public sealed class KasenGrippingBalm() : KasenPotion(PotionRarity.Uncommon, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Grip", 7)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        Splash(target!, "c0392b");
        await Arm.Hold(choiceContext, Owner, target!, DynamicVars["Grip"].IntValue, null);
    }
}

public sealed class KasenHundredRemedies() : KasenPotion(PotionRarity.Rare, TargetType.Self, Term.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(15), new PowerVar<StrengthPower>(2)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        Splash(Owner.Creature, "e0b84a");
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, null);
    }
}
