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
        SetRank(chosen[0], second);
        SetRank(chosen[1], first);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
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

public sealed class SeijaSkyDrop() : TwoFacedCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(28, 15), Block(15)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play, HeavyBlunt);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await GainBlock(play);
    }

    protected override void OnUpgrade()
    {
        UpgradeFaces(8, 4);
        DynamicVars.Block.UpgradeValueBy(4);
    }
}

public sealed class SeijaAmbush() : TwoFacedCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(16, 7), new PowerVar<StrengthPower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<StrengthPower>()];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => UpgradeFaces(5, 4);
}

public sealed class SeijaGhostLantern() : TwoFacedCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3), Block(15)];

    protected override async Task PlayUpright(PlayerChoiceContext context, CardPlay play)
    {
        await Cast();
        await Draw(context);
    }

    protected override Task PlayReversed(PlayerChoiceContext context, CardPlay play) => GainBlock(play);

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(4);
    }
}

/// <summary>The higher the enemy, the harder it falls: a tenth of its HP, up to 40.</summary>
public sealed class SeijaRegicide() : SeijaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const int MostExtra = 40;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(12),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((_, target) => target is null ? 0 : Math.Min(MostExtra, target.CurrentHp / 10)),
        new DynamicVar("Most", MostExtra),
    ];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade() => DynamicVars["CalculationBase"].UpgradeValueBy(6);
}

public sealed class SeijaThousandNeedles() : SeijaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(6),
        new ExtraDamageVar(2),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => Sense.FlipsThisCombat(card)),
    ];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(1);
}

public sealed class SeijaCalmBeforeTheStorm() : SeijaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(9), new RepeatVar(3)];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) == 0;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, HeavyBlunt, Sense.FlipsThisTurn(Owner) == 0 ? DynamicVars.Repeat.IntValue : 1);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeijaMalletBlow() : SeijaCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(8),
        new ExtraDamageVar(4),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => OtherCardsInHand(card).Sum(Rank)),
    ];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(1);
}

public sealed class SeijaUndertow() : SeijaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8), new CardsVar(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        List<CardModel> bottom = PileType.Draw.GetPile(Owner).Cards.TakeLast(DynamicVars.Cards.IntValue).ToList();
        await CardPileCmd.Add(bottom, PileType.Discard);
        int attacks = bottom.Count(card => card.Type == CardType.Attack);
        if (attacks > 0)
        {
            await Attack(choiceContext, cardPlay, Slash, attacks);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeijaMagicBomb() : SeijaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(36)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await Sense.Flip(choiceContext, Owner, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(12);
}

/// <summary>Swaps Strength with an enemy which has more of it.</summary>
public sealed class SeijaBalanceOfPower() : SeijaCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        int difference = cardPlay.Target!.GetPowerAmount<StrengthPower>() - Owner.Creature.GetPowerAmount<StrengthPower>();
        await StealStrength(choiceContext, cardPlay.Target!, difference);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaTurnBackTime() : SeijaCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        List<CardModel> last = PileType.Discard.GetPile(Owner).Cards.TakeLast(DynamicVars.Cards.IntValue).ToList();
        await CardPileCmd.Add(last, PileType.Hand);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class SeijaSpinOut() : SeijaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(2)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        for (int i = 0; i < DynamicVars.Repeat.IntValue; i++)
        {
            await Sense.Flip(choiceContext, Owner, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Repeat.UpgradeValueBy(1);
}

public sealed class SeijaStandYourGround() : SeijaCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(16)];

    protected override bool ShouldGlowGoldInternal => Sense.FlipsThisTurn(this) == 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (Sense.FlipsThisTurn(Owner) == 0)
        {
            await PowerCmd.Apply<BlurPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5);
}

public sealed class SeijaDecoyDoll() : SeijaCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<BufferPower>(1)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<BufferPower>(choiceContext);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaTenguCamera() : SeijaCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SeijaTenguCameraPower>(7)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await InflictAll<SeijaTenguCameraPower>(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars["SeijaTenguCameraPower"].UpgradeValueBy(4);
}

/// <summary>What was dear is cheap: each card in hand costs 3 minus its cost.</summary>
public sealed class SeijaInverseEconomy() : SeijaCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const int Top = 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        Invert(Owner);
    }

    internal static void Invert(Player player)
    {
        foreach (CardModel card in PileType.Hand.GetPile(player).Cards.Where(HasRank).ToList())
        {
            SetRank(card, Math.Max(0, Top - Rank(card)));
        }
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

public sealed class SeijaGrandReversal() : SeijaCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.TwoFaced)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        foreach (CardModel card in PileType.Hand.GetPile(Owner).Cards.Where(card => card is TwoFacedCard).ToList())
        {
            if (card.Pile?.Type == PileType.Hand)
            {
                await CardCmd.AutoPlay(choiceContext, card, null);
            }
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
