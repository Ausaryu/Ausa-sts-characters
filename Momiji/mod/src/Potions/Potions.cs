using MegaCrit.Sts2.Core.Entities.Potions;
using Momiji.Cards;

namespace Momiji.Potions;

[Pool(typeof(MomijiPotionPool))]
public abstract class MomijiPotion : CustomPotionModel
{
    protected abstract string VanillaIcon { get; }
    protected virtual Tip Tips => Tip.None;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override IEnumerable<IHoverTip> ExtraHoverTips => Core.Tips.For(Tips);
    public override string CustomPackedImagePath => Art.Potion(this, VanillaIcon);
    public override string? CustomLargeImagePath => Art.BigPotion(this);
    public override string CustomPackedOutlinePath => Art.PotionOutline(this, VanillaIcon);
}

public sealed class HuntersMusk : MomijiPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override TargetType TargetType => TargetType.AnyEnemy;
    protected override string VanillaIcon => "poison_potion";
    protected override Tip Tips => Tip.Scent;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ScentPower>(8m)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        await PowerCmd.Apply<ScentPower>(choiceContext, target, DynamicVars["ScentPower"].BaseValue, Owner.Creature, null);
    }
}

public sealed class ClearsightDrops : MomijiPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override TargetType TargetType => TargetType.Self;
    protected override string VanillaIcon => "weak_potion";
    protected override Tip Tips => Tip.Scout;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Scout", 6m), new CardsVar(3)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await ScoutCmd.Scout(choiceContext, Owner, DynamicVars["Scout"].IntValue);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>Saké de promotion : deux Pièces déjà promues, gratuites ce tour.</summary>
public sealed class PromotionSake : MomijiPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override TargetType TargetType => TargetType.Self;
    protected override string VanillaIcon => "ghost_in_a_jar";
    protected override Tip Tips => Tip.Promote;
    public override IEnumerable<IHoverTip> ExtraHoverTips =>
        base.ExtraHoverTips.Append(HoverTipFactory.FromCard<DragonKing>()).Append(HoverTipFactory.FromCard<DragonHorse>());

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        ICombatState combat = Owner.Creature.CombatState!;
        List<CardModel> forms = [combat.CreateCard<DragonKing>(Owner), combat.CreateCard<DragonHorse>(Owner)];
        foreach (CardModel form in forms)
        {
            form.EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
        }
        await CardPileCmd.AddGeneratedCardsToCombat(forms, PileType.Hand, Owner);
    }
}
