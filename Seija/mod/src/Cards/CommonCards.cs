using MegaCrit.Sts2.Core.Models.Powers;
using SeijaKijin.Rules;

namespace SeijaKijin.Cards;

public sealed class SeijaMirrorDanmaku() : TwoFacedStrike(1, CardRarity.Common, TargetType.AllEnemies, 5, 9, 2, 3);

public sealed class SeijaInvertedKick() : SeijaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8), new CardsVar(1)];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, Blunt);
        if (Sense.FlipsThisTurn(Owner) > 0)
        {
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeijaFallUpward() : SeijaCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(14)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await Sense.Flip(choiceContext, Owner, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

public sealed class SeijaStuckOutTongue() : TwoFacedCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [Damage(3), new PowerVar<WeakPower>(1), new PowerVar<VulnerablePower>(1)];

    protected override async Task PlayUpright(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Inflict<WeakPower>(context, play.Target!);
    }

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Inflict<VulnerablePower>(context, play.Target!);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeijaDoubleTalk() : SeijaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(5), new RepeatVar(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Slash, DynamicVars.Repeat.IntValue);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class SeijaReverseHierarchy() : TwoFacedCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. BlockFaces(4, 11), new CardsVar(1)];

    protected override async Task PlayUpright(PlayerChoiceContext context, CardPlay play)
    {
        await GainCalculatedBlock(play);
        await Draw(context);
    }

    protected override Task PlayReversed(PlayerChoiceContext context, CardPlay play) => GainCalculatedBlock(play);

    protected override void OnUpgrade() => UpgradeFaces(3, 3);
}

public sealed class SeijaRiftUmbrella() : SeijaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Flip)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Sense.Set(choiceContext, Owner, reversed: true, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SeijaChangeOfHeart() : SeijaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Sense.Flip(choiceContext, Owner, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SeijaOutlawHideout() : SeijaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(6),
        new CalculationExtraVar(5),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier((card, _) => Sense.FlipsThisTurn(card) > 0 ? 1 : 0),
    ];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) > 0;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade() => DynamicVars["CalculationBase"].UpgradeValueBy(3);
}

public sealed class SeijaMockBow() : SeijaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6), new PowerVar<WeakPower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        foreach (Creature enemy in CombatState!.HittableEnemies.ToList())
        {
            await Inflict<WeakPower>(choiceContext, enemy);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
