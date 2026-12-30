using SeijaKijin.Rules;

namespace SeijaKijin.Cards;

public sealed class SeijaDreamBow() : TwoFacedCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(26, 13), new CardsVar(3)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play, HeavyBlunt);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await Draw(context);
    }

    protected override void OnUpgrade() => UpgradeFaces(8, 5);
}

public sealed class SeijaGekokujo() : SeijaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(13),
        new ExtraDamageVar(13),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, target) => IsStronger(card, target) ? 1 : 0),
    ];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        AttackCalculated(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade()
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(4);
        DynamicVars.ExtraDamage.UpgradeValueBy(4);
    }

    private static bool IsStronger(CardModel card, Creature? target) =>
        card.IsMutable && target is not null && card.Owner is { } owner && target.CurrentHp > owner.Creature.CurrentHp;
}

/// <summary>Two cards in hand trade what they cost now.</summary>
public sealed class SeijaSwapRanks() : SeijaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (PileType.Hand.GetPile(Owner).Cards.Count(HasRank) < 2)
        {
            return;
        }

        CardSelectorPrefs prefs = new(new LocString("card_selection", "SEIJA_TO_SWAP"), 2);
        List<CardModel> chosen = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, HasRank, this)).ToList();
        if (chosen.Count < 2)
        {
            return;
        }

        int first = Rank(chosen[0]), second = Rank(chosen[1]);
        chosen[0].EnergyCost.SetThisTurnOrUntilPlayed(second);
        chosen[1].EnergyCost.SetThisTurnOrUntilPlayed(first);
        foreach (CardModel card in chosen)
        {
            card.InvokeEnergyCostChanged();
        }
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);

    // The cost of the card itself: the discounts of powers still apply after the swap, and only once.
    private static int Rank(CardModel card) => card.EnergyCost.GetWithModifiers(CostModifiers.Local);

    private static bool HasRank(CardModel card) => !card.EnergyCost.CostsX && card.EnergyCost.Canonical >= 0;
}

public sealed class SeijaInvertedCastle() : SeijaCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(14),
        new CalculationExtraVar(5),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier((card, _) => Sense.FlipsThisTurn(card)),
    ];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade()
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(4);
        DynamicVars["CalculationExtra"].UpgradeValueBy(1);
    }
}

/// <summary>What the Archaic Tooth makes of <see cref="SeijaReverseNeedle"/>.</summary>
public sealed class SeijaTrueReverseNeedle() : TwoFacedStrike(1, CardRarity.Ancient, TargetType.AnyEnemy, 14, 22, 4, 6);
