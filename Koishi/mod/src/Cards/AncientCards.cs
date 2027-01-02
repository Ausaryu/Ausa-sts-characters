using KoishiKomeiji.Powers;

namespace KoishiKomeiji.Cards;

public sealed class KoishiRoseOfTheDeep() : UnconsciousCard(0, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(12)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, hits: LeftWasPlayed ? 2 : 1);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class KoishiUnconsciousForm() : KoishiPowerCard<KoishiUnconsciousFormPower>(2, CardRarity.Ancient, 2)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip, HoverTipFactory.FromPower<StrengthPower>()];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
