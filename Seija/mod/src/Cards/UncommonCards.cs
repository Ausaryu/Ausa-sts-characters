using SeijaKijin.Rules;

namespace SeijaKijin.Cards;

public sealed class SeijaEvilInTheMirror() : TwoFacedCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(20, 10), Block(12)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play, HeavyBlunt);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await GainBlock(play);
    }

    protected override void OnUpgrade()
    {
        UpgradeFaces(6, 3);
        DynamicVars.Block.UpgradeValueBy(3);
    }
}

public sealed class SeijaNeedleRain() : SeijaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        Damage(5),
        new CalculationBaseVar(1),
        new CalculationExtraVar(1),
        new CalculatedVar("Hits").WithMultiplier((card, _) => Sense.FlipsThisTurn(card)),
    ];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) > 0;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Slash, (int)((CalculatedVar)DynamicVars["Hits"]).Calculate(cardPlay.Target));

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class SeijaOverturnEverything() : SeijaCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(16), new EnergyVar(1)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        int flips = card == this ? Sense.FlipsThisTurn(this) : 0;
        modifiedCost = flips > 0 ? Math.Max(0, originalCost - flips * DynamicVars.Energy.BaseValue) : originalCost;
        return modifiedCost != originalCost;
    }

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

public sealed class SeijaInvertedWorld() : TwoFacedCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2), new EnergyVar(2)];

    protected override async Task PlayUpright(PlayerChoiceContext context, CardPlay play)
    {
        await Cast();
        await Draw(context);
    }

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await Cast();
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class SeijaWrongWayLabel() : SeijaCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.TwoFaced)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (PileType.Hand.GetPile(Owner).Cards.Any(card => card is TwoFacedCard))
        {
            CardSelectorPrefs prefs = new(new LocString("card_selection", "SEIJA_TO_TURN_CONTRARY"), 1);
            IEnumerable<CardModel> chosen =
                await CardSelectCmd.FromHand(choiceContext, Owner, prefs, card => card is TwoFacedCard, this);
            foreach (TwoFacedCard card in chosen.OfType<TwoFacedCard>().ToList())
            {
                card.TurnContrary();
            }
        }

        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class SeijaFeignedObedience() : SeijaCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(13), new CardsVar(2)];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) == 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (Sense.FlipsThisTurn(Owner) == 0)
        {
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}
