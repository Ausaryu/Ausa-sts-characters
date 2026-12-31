using SeijaKijin.Rules;

namespace SeijaKijin.Cards;

public sealed class SeijaMirrorDanmaku() : TwoFacedStrike(1, CardRarity.Common, TargetType.AllEnemies, 5, 8, 2, 3);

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
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5), new PowerVar<WeakPower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await InflictAll<WeakPower>(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SeijaLowBlow() : SeijaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7), new PowerVar<VulnerablePower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool stronger = IsStronger(this, cardPlay.Target);
        await Attack(choiceContext, cardPlay, Blunt);
        if (stronger)
        {
            await Inflict<VulnerablePower>(choiceContext, cardPlay.Target!);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeijaPettyTheft() : SeijaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await TakeFromBottom(choiceContext, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeijaQuietNeedle() : SeijaCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(8),
        new ExtraDamageVar(4),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => Sense.FlipsThisTurn(card) == 0 ? 1 : 0),
    ];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) == 0;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay);

    protected override void OnUpgrade()
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(2);
        DynamicVars.ExtraDamage.UpgradeValueBy(2);
    }
}

public sealed class SeijaPinwheel() : SeijaCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) > 0;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Slash, Sense.FlipsThisTurn(Owner) > 0 ? 2 : 1);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class SeijaSlapAndTickle() : TwoFacedCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(10, 5), Block(6)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play, Blunt);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await GainBlock(play);
    }

    protected override void OnUpgrade()
    {
        UpgradeFaces(3, 2);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

public sealed class SeijaTumblingSky() : TwoFacedCard(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(13, 8), new PowerVar<WeakPower>(1)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play, HeavyBlunt);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await InflictAll<WeakPower>(context);
    }

    protected override void OnUpgrade() => UpgradeFaces(4, 3);
}

public sealed class SeijaSchemingRetreat() : TwoFacedCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. BlockFaces(8, 4), new EnergyVar(1)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => GainCalculatedBlock(play);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await GainCalculatedBlock(play);
        await PowerCmd.Apply<EnergyNextTurnPower>(context, Owner.Creature, DynamicVars.Energy.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => UpgradeFaces(3, 3);
}

public sealed class SeijaPlayDead() : SeijaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7), new CardsVar(1)];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) == 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (Sense.FlipsThisTurn(Owner) == 0)
        {
            await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SeijaBottomsUp() : SeijaCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (PileType.Draw.GetPile(Owner).Cards.LastOrDefault() is { } bottom)
        {
            await CardPileCmd.Add(bottom, PileType.Draw, CardPilePosition.Top);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SeijaLevelDown() : SeijaCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (!PileType.Hand.GetPile(Owner).Cards.Any(IsExpensive))
        {
            return;
        }

        CardSelectorPrefs prefs = new(new LocString("card_selection", "SEIJA_TO_LEVEL_DOWN"), 1);
        foreach (CardModel card in (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, IsExpensive, this)).ToList())
        {
            SetRank(card, Rank(card) - 1);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);

    private static bool IsExpensive(CardModel card) => Rank(card) >= 2;
}
