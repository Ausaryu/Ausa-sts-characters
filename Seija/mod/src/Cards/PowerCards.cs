using SeijaKijin.Powers;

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

public sealed class SeijaAmanojaku() : SeijaPowerCard<SeijaAmanojakuPower>(1, CardRarity.Uncommon, 3, 1, Term.Flip);

public sealed class SeijaContradiction() : SeijaPowerCard<SeijaContradictionPower>(1, CardRarity.Uncommon, 4, 2, Term.Flip);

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
