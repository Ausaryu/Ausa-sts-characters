using KoishiKomeiji.Powers;

namespace KoishiKomeiji.Cards;

/// <summary>A card which only gives its owner a power.</summary>
public abstract class KoishiPowerCard<TPower>(int cost, CardRarity rarity, int amount)
    : KoishiCard(cost, CardType.Power, rarity, TargetType.Self)
    where TPower : PowerModel
{
    protected DynamicVar Power => DynamicVars[nameof(Power)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(nameof(Power), amount)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain(choiceContext);

    protected async Task<TPower?> Gain(PlayerChoiceContext context)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        return await PowerCmd.Apply<TPower>(context, Owner.Creature, Power.BaseValue, Owner.Creature, this);
    }
}

public sealed class KoishiEmptyMind() : KoishiPowerCard<KoishiEmptyMindPower>(1, CardRarity.Uncommon, 6)
{
    protected override void OnUpgrade() => Power.UpgradeValueBy(2);
}

public sealed class KoishiEarthSpiritsPalace() : KoishiPowerCard<KoishiEarthSpiritsPalacePower>(1, CardRarity.Uncommon, 2)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class KoishiSecretGarden() : KoishiPowerCard<KoishiSecretGardenPower>(1, CardRarity.Uncommon, 1)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<KoishiPebbles>(), HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class KoishiButterflyMind() : KoishiPowerCard<KoishiButterflyMindPower>(2, CardRarity.Uncommon, 1)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KoishiTrainOfThought() : KoishiPowerCard<KoishiTrainOfThoughtPower>(1, CardRarity.Uncommon, 8)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => Power.UpgradeValueBy(3);
}

public sealed class KoishiEmbersOfLove() : KoishiPowerCard<KoishiEmbersOfLovePower>(1, CardRarity.Uncommon, 2)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => Power.UpgradeValueBy(1);
}

public sealed class KoishiNonchalance() : KoishiPowerCard<KoishiNonchalancePower>(1, CardRarity.Uncommon, 1)
{
    protected override void OnUpgrade() => Power.UpgradeValueBy(1);
}

public sealed class KoishiOutOfSight() : KoishiPowerCard<KoishiOutOfSightPower>(1, CardRarity.Uncommon, 6)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => Power.UpgradeValueBy(3);
}

public sealed class KoishiMaryCalls() : KoishiPowerCard<KoishiMaryCallsPower>(1, CardRarity.Uncommon, 3)
{
    private DynamicVar Increase => DynamicVars[nameof(Increase)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new DynamicVar(nameof(Increase), 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (await Gain(choiceContext) is { } power)
        {
            power.Increase.BaseValue = Increase.BaseValue;
        }
    }

    protected override void OnUpgrade() => Increase.UpgradeValueBy(1);
}

public sealed class KoishiEchoOfTheId() : KoishiPowerCard<KoishiEchoOfTheIdPower>(3, CardRarity.Rare, 1)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KoishiBrambleSwarm() : KoishiPowerCard<KoishiBrambleSwarmPower>(2, CardRarity.Rare, 2)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => Power.UpgradeValueBy(1);
}

public sealed class KoishiLoveOfEmbers() : KoishiPowerCard<KoishiLoveOfEmbersPower>(2, CardRarity.Rare, 2)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override void OnUpgrade() => Power.UpgradeValueBy(1);
}

public sealed class KoishiFixation() : KoishiPowerCard<KoishiFixationPower>(1, CardRarity.Rare, 1)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class KoishiOverflow() : KoishiPowerCard<KoishiOverflowPower>(1, CardRarity.Rare, 3)
{
    protected override void OnUpgrade() => Power.UpgradeValueBy(1);
}

public sealed class KoishiFullBloom() : KoishiPowerCard<KoishiFullBloomPower>(2, CardRarity.Rare, 1)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip, HoverTipFactory.FromPower<StrengthPower>()];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KoishiHartmannsYoukaiGirl() : KoishiPowerCard<KoishiHartmannsYoukaiGirlPower>(2, CardRarity.Rare, 1)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KoishiDominoEffect() : KoishiPowerCard<KoishiDominoEffectPower>(2, CardRarity.Rare, 5)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override void OnUpgrade() => Power.UpgradeValueBy(2);
}

public sealed class KoishiSilentMind() : KoishiPowerCard<KoishiSilentMindPower>(2, CardRarity.Rare, 14)
{
    protected override void OnUpgrade() => Power.UpgradeValueBy(5);
}

public sealed class KoishiHatTrick() : KoishiPowerCard<KoishiHatTrickPower>(1, CardRarity.Rare, 6)
{
    protected override void OnUpgrade() => Power.UpgradeValueBy(3);
}
