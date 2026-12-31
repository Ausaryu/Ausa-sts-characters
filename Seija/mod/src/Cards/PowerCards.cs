
namespace SeijaKijin.Cards;

/// <summary>A card which only gives its owner a power.</summary>
public abstract class SeijaPowerCard<TPower>(int cost, CardRarity rarity, decimal amount, decimal upgrade, Term terms)
    : SeijaCard(cost, CardType.Power, rarity, TargetType.Self, terms)
    where TPower : PowerModel
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<TPower>(amount)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<TPower>(choiceContext);

    protected override void OnUpgrade() => DynamicVars[typeof(TPower).Name].UpgradeValueBy(upgrade);
}

public sealed class SeijaAmanojaku() : SeijaPowerCard<SeijaAmanojakuPower>(1, CardRarity.Uncommon, 4, 2, Term.Flip);

public sealed class SeijaContradiction() : SeijaPowerCard<SeijaContradictionPower>(1, CardRarity.Uncommon, 4, 2, Term.Flip);

public sealed class SeijaStatusQuo() : SeijaPowerCard<SeijaStatusQuoPower>(1, CardRarity.Uncommon, 5, 2, Term.Flip);

public sealed class SeijaPendulum() : SeijaPowerCard<SeijaPendulumPower>(1, CardRarity.Uncommon, 1, 0, Term.Flip)
{
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class SeijaLawOfTheSmall() : SeijaPowerCard<SeijaLawOfTheSmallPower>(1, CardRarity.Uncommon, 3, 1, Term.None);

public sealed class SeijaRebellion() : SeijaPowerCard<SeijaRebellionPower>(1, CardRarity.Rare, 1, 0, Term.Flip)
{
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class SeijaTwoFaces() : SeijaPowerCard<SeijaTwoFacesPower>(3, CardRarity.Rare, 1, 0, Term.TwoFaced)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaGensokyoOverturned() : SeijaPowerCard<SeijaGensokyoOverturnedPower>(2, CardRarity.Ancient, 1, 0, Term.Flip)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaMomentum() : SeijaPowerCard<SeijaMomentumPower>(1, CardRarity.Uncommon, 2, 1, Term.Flip);

public sealed class SeijaSpite() : SeijaPowerCard<SeijaSpitePower>(1, CardRarity.Uncommon, 6, 3, Term.None);

public sealed class SeijaStubbornness() : SeijaPowerCard<SeijaStubbornnessPower>(2, CardRarity.Uncommon, 1, 0, Term.Flip)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaAnarchy() : SeijaPowerCard<SeijaAnarchyPower>(3, CardRarity.Rare, 1, 0, Term.None)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaHourglass() : SeijaPowerCard<SeijaHourglassPower>(1, CardRarity.Rare, 1, 0, Term.Flip)
{
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class SeijaImmovable() : SeijaPowerCard<SeijaImmovablePower>(2, CardRarity.Rare, 2, 1, Term.Flip);

public sealed class SeijaMirrorWorld() : SeijaPowerCard<SeijaMirrorWorldPower>(2, CardRarity.Rare, 1, 0, Term.None)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<FrailPower>()];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaFromBelow() : SeijaPowerCard<SeijaFromBelowPower>(2, CardRarity.Rare, 1, 0, Term.None)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaPeckingOrder() : SeijaPowerCard<SeijaPeckingOrderPower>(1, CardRarity.Rare, 6, 3, Term.None);
