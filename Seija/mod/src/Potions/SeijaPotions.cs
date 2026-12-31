using Godot;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SeijaKijin.Cards;
using SeijaKijin.Rules;

namespace SeijaKijin.Potions;

/// <summary>Draws first: the new cards then show the face they will play.</summary>
public sealed class SeijaUpsideDownBottle : PotionModel
{
    public override PotionRarity Rarity => PotionRarity.Common;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.AnyPlayer;

    public override IEnumerable<IHoverTip> ExtraHoverTips => Terms.HoverTips(Term.Flip);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        NCombatRoom.Instance?.PlaySplashVfx(target!, new Color("c0392b"));
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, target!.Player!);
        await Sense.Flip(choiceContext, target.Player!);
    }
}

public sealed class SeijaDuplicitySerum : PotionModel
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    public override IEnumerable<IHoverTip> ExtraHoverTips => Terms.HoverTips(Term.TwoFaced);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SeijaDoubleAgentPower>(2)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, new Color("c0392b"));
        await PowerCmd.Apply<SeijaDoubleAgentPower>(
            choiceContext, Owner.Creature, DynamicVars["SeijaDoubleAgentPower"].BaseValue, Owner.Creature, null);
    }
}

public sealed class SeijaInversionElixir : PotionModel
{
    public override PotionRarity Rarity => PotionRarity.Rare;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.AnyPlayer;

    protected override Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        NCombatRoom.Instance?.PlaySplashVfx(target!, new Color("c0392b"));
        SeijaInverseEconomy.Invert(target!.Player!);
        return Task.CompletedTask;
    }
}
