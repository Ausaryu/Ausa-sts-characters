using MegaCrit.Sts2.Core.Entities.Potions;

namespace Doremi.Potions;

[Pool(typeof(DoremiPotionPool))]
public abstract class DoremiPotion : CustomPotionModel
{
    protected abstract string VanillaIcon { get; }
    protected virtual Tip Tips => Tip.None;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override IEnumerable<IHoverTip> ExtraHoverTips => Core.Tips.For(Tips);
    public override string CustomPackedImagePath => Art.Potion(this, VanillaIcon);
    public override string? CustomLargeImagePath => Art.BigPotion(this);
    public override string CustomPackedOutlinePath => Art.PotionOutline(this, VanillaIcon);
}

public sealed class SleepingDraught : DoremiPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override TargetType TargetType => TargetType.AnyEnemy;
    protected override string VanillaIcon => "weak_potion";
    protected override Tip Tips => Tip.Drowsy;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DrowsyPower>(10m)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        await PowerCmd.Apply<DrowsyPower>(choiceContext, target, DynamicVars["DrowsyPower"].BaseValue, Owner.Creature, null);
    }
}

public sealed class WarmMilk : DoremiPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override TargetType TargetType => TargetType.Self;
    protected override string VanillaIcon => "ghost_in_a_jar";
    protected override Tip Tips => Tip.SheepPlus;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override Task OnUse(PlayerChoiceContext choiceContext, Creature? target) =>
        DreamCmd.AddSheep(Owner, DynamicVars.Cards.IntValue, PileType.Hand, upgraded: true);
}

public sealed class BottledNightmare : DoremiPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override TargetType TargetType => TargetType.AllEnemies;
    protected override string VanillaIcon => "poison_potion";
    protected override Tip Tips => Tip.Terror;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<NightTerrorPower>(15m)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target) =>
        await PowerCmd.Apply<NightTerrorPower>(choiceContext, Owner.Creature.CombatState!.HittableEnemies.ToList(),
            DynamicVars["NightTerrorPower"].BaseValue, Owner.Creature, null);
}
