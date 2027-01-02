using KasenIbaraki.Rules;

namespace KasenIbaraki.Cards;

// The cards of the Vows and of the Lapses.

public sealed class KasenVowPatience() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Vow), IVowCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7), Reward(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await TakeVow<KasenVowPatiencePower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Reward", 1);
}

public sealed class KasenVowFasting() : KasenCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Vow), IVowCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(3), Reward(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await TakeVow<KasenVowFastingPower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Block", 3);
}

public sealed class KasenAblutions() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7), new CardsVar(1)];

    protected override bool ShouldGlowGoldInternal => Vows.IsUnderVow(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (Vows.IsUnderVow(this))
        {
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade() => Upgrade("Block", 3);
}

public sealed class KasenSmallLapse() : KasenCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Lapse)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1), new EnergyVar(1)];

    protected override bool ShouldGlowGoldInternal => Vows.IsUnderVow(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (await Vows.Break(choiceContext, Owner))
        {
            await GainEnergy();
        }

        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

public sealed class KasenReprimand() : KasenCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8), Weak(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await Inflict<WeakPower>(choiceContext, cardPlay.Target!);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Damage", 2);
        Upgrade("WeakPower", 1);
    }
}

public sealed class KasenMountainWalk() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6), new PowerVar<DrawCardsNextTurnPower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Gain<DrawCardsNextTurnPower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Block", 3);
}

public sealed class KasenVowSilence() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Vow), IVowCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(8), Reward(8), new IntVar("Limit", KasenVowSilencePower.MaxCards)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await TakeVow<KasenVowSilencePower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Block", 2);
        Upgrade("Reward", 3);
    }
}

public sealed class KasenVowPalm() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Vow), IVowCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(9), Reward(9)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await TakeVow<KasenVowPalmPower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Damage", 3);
        Upgrade("Reward", 3);
    }
}

public sealed class KasenVowRestraint() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Vow), IVowCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6), Reward(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await TakeVow<KasenVowRestraintPower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Block", 2);
        Upgrade("Reward", 3);
    }
}

public sealed class KasenLevitation() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(7, 6, card => Vows.KeptLastTurn(card) ? 1 : 0);

    protected override bool ShouldGlowGoldInternal => Vows.KeptLastTurn(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 2);
        Upgrade("CalculationExtra", 2);
    }
}

public sealed class KasenFeast() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Lapse)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override bool ShouldGlowGoldInternal => Vows.IsUnderVow(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool lapsed = await Vows.Break(choiceContext, Owner);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue + (lapsed ? 2 : 0), Owner);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

public sealed class KasenForbiddenSip() : KasenCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Lapse)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Vows.Break(choiceContext, Owner);
        await Gain<VigorPower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("VigorPower", 3);
}

public sealed class KasenBadExcuse() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Lapse)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(7, 7, card => Vows.LapsedThisTurn(card) ? 1 : 0);

    protected override bool ShouldGlowGoldInternal => Vows.LapsedThisTurn(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 2);
        Upgrade("CalculationExtra", 2);
    }
}

public sealed class KasenSermon() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Weak(1), Vulnerable(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await InflictAll<WeakPower>(choiceContext);
        await InflictAll<VulnerablePower>(choiceContext);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenPrayerBeads() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6), new PowerVar<KasenTirelessPower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Gain<KasenTirelessPower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Block", 3);
}

public sealed class KasenHermitageGate() : KasenCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(12), new PowerVar<BlockNextTurnPower>(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Gain<BlockNextTurnPower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Block", 3);
        Upgrade("BlockNextTurnPower", 2);
    }
}

public sealed class KasenBitterMedicine() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(4), Block(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Heal();
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade() => Upgrade("Heal", 2);
}

public sealed class KasenCraneStep() : KasenCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(3, 3, card => Vows.IsUnderVow(card) ? 1 : 0);

    protected override bool ShouldGlowGoldInternal => Vows.IsUnderVow(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade() => Upgrade("CalculationBase", 2);
}

public sealed class KasenOniGlint() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Lapse)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamagePlus(8, 8, card => Vows.LapsedThisTurn(card) ? 1 : 0);

    protected override bool ShouldGlowGoldInternal => Vows.LapsedThisTurn(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 3);
        Upgrade("ExtraDamage", 3);
    }
}

public sealed class KasenThousandDays() : KasenCard(1, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenThousandPower>(6)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenThousandPower>(choiceContext);

    protected override void OnUpgrade() => Upgrade("KasenThousandPower", 3);
}

public sealed class KasenEnlightenment() : KasenCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainEnergy();
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

public sealed class KasenSageBody() : KasenCard(2, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenSagePower>(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenSagePower>(choiceContext);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenOniNature() : KasenCard(1, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Lapse)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenOniNaturePower>(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenOniNaturePower>(choiceContext);

    protected override void OnUpgrade() => Upgrade("KasenOniNaturePower", 1);
}

public sealed class KasenDrunkenNight() : KasenCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Lapse)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(2), new CardsVar(1)];

    protected override bool ShouldGlowGoldInternal => Vows.IsUnderVow(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool lapsed = await Vows.Break(choiceContext, Owner);
        await Gain<StrengthPower>(choiceContext);
        if (lapsed)
        {
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade() => Upgrade("StrengthPower", 1);
}

public sealed class KasenEternalVow() : KasenCard(2, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenEternalVowPower>(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenEternalVowPower>(choiceContext);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenMedicineBox() : KasenCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(6), new PowerVar<StrengthPower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Heal();
        await Gain<StrengthPower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Heal", 3);
}

public sealed class KasenBecomeOne() : KasenCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(12), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        Pack.Rest(Owner);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Block", 5);
}

public sealed class KasenSummitSilence() : KasenCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(8, 10, card => Vows.IsUnderVow(card) ? 1 : 0);

    protected override bool ShouldGlowGoldInternal => Vows.IsUnderVow(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade() => Upgrade("CalculationBase", 4);
}
