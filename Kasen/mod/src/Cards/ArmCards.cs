using KasenIbaraki.Rules;

namespace KasenIbaraki.Cards;

// The cards of the arm.

public sealed class KasenGrip() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5), Grip(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Hold(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Block", 2);
        Upgrade("Grip", 1);
    }
}

public sealed class KasenSnapBack() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Recall)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5)];

    protected override bool ShouldGlowGoldInternal => Arm.IsAway(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Arm.Recall(choiceContext, Owner, this);
    }

    protected override void OnUpgrade() => Upgrade("Block", 4);
}

public sealed class KasenTightBandage() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7), Grip(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Tighten(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Block", 2);
        Upgrade("Grip", 1);
    }
}

public sealed class KasenTrip() : KasenCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7), Vulnerable(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await Inflict<VulnerablePower>(choiceContext, cardPlay.Target!);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Damage", 2);
        Upgrade("VulnerablePower", 1);
    }
}

public sealed class KasenHermitSlap() : KasenCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4), Weak(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await Inflict<WeakPower>(choiceContext, cardPlay.Target!);
    }

    protected override void OnUpgrade() => Upgrade("Damage", 3);
}

public sealed class KasenBoulderToss() : HoldingStrike(2, CardRarity.Common, damage: 13, grip: 2, damageUpgrade: 4, gripUpgrade: 1);

public sealed class KasenPressurePoints() : KasenCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4), new RepeatVar(2), Grip(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, Blunt, DynamicVars.Repeat.IntValue);
        await Tighten(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Damage", 1);
        Upgrade("Grip", 1);
    }
}

public sealed class KasenVise() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Grip(4), Vulnerable(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hold(choiceContext, cardPlay);
        await Inflict<VulnerablePower>(choiceContext, cardPlay.Target!);
    }

    protected override void OnUpgrade() => Upgrade("Grip", 2);
}

public sealed class KasenChangeGrip() : KasenCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Grip(1), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Arm.Hold(choiceContext, Owner, cardPlay.Target!, DynamicVars["Grip"].IntValue, this, keptShare: 1m);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Grip", 2);
}

public sealed class KasenDrag() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(9), Vulnerable(2)];

    protected override bool ShouldGlowGoldInternal => Arm.IsAway(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        if (Arm.HoldOf(Owner)?.Owner == cardPlay.Target)
        {
            await Inflict<VulnerablePower>(choiceContext, cardPlay.Target!);
        }
    }

    protected override void OnUpgrade() => Upgrade("Damage", 4);
}

public sealed class KasenFlyingBandages() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(5), Weak(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, Slash);
        await InflictAll<WeakPower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Damage", 3);
}

public sealed class KasenSmother() : KasenCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Weak(4), Vulnerable(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Inflict<WeakPower>(choiceContext, cardPlay.Target!);
        await Inflict<VulnerablePower>(choiceContext, cardPlay.Target!);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenFingerMarks() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamagePlus(7, 1, Arm.GripOf);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay);

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 1);
        Upgrade("ExtraDamage", 1);
    }
}

public sealed class KasenPhantomBlow() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamagePlus(7, 7, card => Arm.IsAway(card) ? 1 : 0);

    protected override bool ShouldGlowGoldInternal => Arm.IsAway(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 2);
        Upgrade("ExtraDamage", 2);
    }
}

public sealed class KasenAnchor() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(6, 1, Arm.GripOf);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade() => Upgrade("CalculationBase", 3);
}

public sealed class KasenLinenBrace() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(7, 5, card => Arm.IsAway(card) ? 0 : 1);

    protected override bool ShouldGlowGoldInternal => !Arm.IsAway(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade() => Upgrade("CalculationBase", 3);
}

public sealed class KasenWanderingHand() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Grip(2), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hold(choiceContext, cardPlay);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

public sealed class KasenCrush() : KasenCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Recall)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(14)];

    protected override bool ShouldGlowGoldInternal => Arm.IsAway(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await Arm.Recall(choiceContext, Owner, this);
    }

    protected override void OnUpgrade() => Upgrade("Damage", 5);
}

public sealed class KasenPinchedNerve() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Hold)
{
    protected override bool ShouldGlowGoldInternal => Arm.IsAway(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Arm.Tighten(choiceContext, Owner, Arm.GripOf(this), this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenOniArm() : KasenCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamagePlus(12, 2, Arm.GripOf);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade() => Upgrade("ExtraDamage", 1);
}

public sealed class KasenHundredHands() : KasenCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenHundredPower>(6)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenHundredPower>(choiceContext);

    protected override void OnUpgrade() => Upgrade("KasenHundredPower", 3);
}

public sealed class KasenBrokenSeal() : KasenCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, Term.Hold)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Grip(Arm.MaxGrip)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Hold(choiceContext, cardPlay);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenMountainGrip() : KasenCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(12, 2, Arm.GripOf);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade() => Upgrade("CalculationBase", 5);
}

public sealed class KasenTearOff() : KasenCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Recall)
{
    private const int Factor = 2;

    protected override bool ShouldGlowGoldInternal => Arm.IsAway(this);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Arm.Recall(choiceContext, Owner, this, Factor);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenLoneArm() : KasenCard(1, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Recall)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenLoneArmPower>(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenLoneArmPower>(choiceContext);

    protected override void OnUpgrade() => Upgrade("KasenLoneArmPower", 1);
}

public sealed class KasenForcefulReturn() : KasenCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Term.Recall)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override bool ShouldGlowGoldInternal => Arm.IsAway(this);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Arm.Recall(choiceContext, Owner, this, everyone: true);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

public sealed class KasenNoEscape() : KasenCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Weak(3), Vulnerable(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await InflictAll<WeakPower>(choiceContext);
        await InflictAll<VulnerablePower>(choiceContext);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenDebtOfFlesh() : KasenCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(4), new EnergyVar(2), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered, this, cardPlay);
        await GainEnergy();
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}
