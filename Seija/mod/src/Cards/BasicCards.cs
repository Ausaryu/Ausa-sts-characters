namespace SeijaKijin.Cards;

public sealed class StrikeSeija() : SeijaCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class DefendSeija() : SeijaCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainBlock(cardPlay);

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>A two-faced attack whose faces only differ by their damage.</summary>
public abstract class TwoFacedStrike(
    int cost, CardRarity rarity, TargetType target, decimal upright, decimal reversed, decimal uprightUpgrade, decimal reversedUpgrade)
    : TwoFacedCard(cost, CardType.Attack, rarity, target)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamageFaces(upright, reversed);

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play);

    protected override Task PlayReversed(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play);

    protected override void OnUpgrade() => UpgradeFaces(uprightUpgrade, reversedUpgrade);
}

public sealed class SeijaReverseNeedle() : TwoFacedStrike(1, CardRarity.Basic, TargetType.AnyEnemy, 6, 10, 2, 3);

public sealed class SeijaElusiveCloth() : TwoFacedCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockFaces(5, 9);

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => GainCalculatedBlock(play);

    protected override Task PlayReversed(PlayerChoiceContext context, CardPlay play) => GainCalculatedBlock(play);

    protected override void OnUpgrade() => UpgradeFaces(2, 3);
}
