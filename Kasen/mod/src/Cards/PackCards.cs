using KasenIbaraki.Rules;

namespace KasenIbaraki.Cards;

// The cards of the animals.

public sealed class KasenClawsOut() : KasenCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamagePlus(7, 4, card => Pack.Tired(card) > 0 ? 1 : 0);

    protected override bool ShouldGlowGoldInternal => Pack.Tired(this) > 0;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, Slash);

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 2);
        Upgrade("ExtraDamage", 2);
    }
}

public sealed class KasenShelteringWing() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(6, 2, Pack.Count);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainCalculatedBlock(cardPlay);

    protected override void OnUpgrade() => Upgrade("CalculationBase", 3);
}

public sealed class KasenHeel() : KasenCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Order)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Order(choiceContext);

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

public sealed class KasenTreat() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Pack.Rest(Owner);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

public sealed class KasenFollowTrail() : KasenCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Vulnerable(1), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Inflict<VulnerablePower>(choiceContext, cardPlay.Target!);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("VulnerablePower", 1);
}

public sealed class KasenJointCharge() : KasenCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await Order(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Damage", 3);
}

public sealed class KasenBeatTheBushes() : KasenCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamagePlus(4, 2, Pack.Count);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, Slash);

    protected override void OnUpgrade() => Upgrade("CalculationBase", 3);
}

public sealed class KasenTigerLeap() : KasenCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(12)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await Order(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Damage", 4);
}

public sealed class KasenEagleCry() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Weak(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await InflictAll<WeakPower>(choiceContext);
        await Order(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("WeakPower", 1);
}

public sealed class KasenQuickLightning() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4), new RepeatVar(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Slash, DynamicVars.Repeat.IntValue);

    protected override void OnUpgrade() => Upgrade("Damage", 2);
}

public sealed class KasenMistBreath() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Weak(2), Vulnerable(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Inflict<WeakPower>(choiceContext, cardPlay.Target!);
        await Inflict<VulnerablePower>(choiceContext, cardPlay.Target!);
    }

    protected override void OnUpgrade()
    {
        Upgrade("WeakPower", 1);
        Upgrade("VulnerablePower", 1);
    }
}

public sealed class KasenCrossedAttack() : KasenCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Order)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Order(choiceContext);
        await Order(choiceContext);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenEarnedRest() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => BlockPlus(5, 4, Pack.Tired);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainCalculatedBlock(cardPlay);
        Pack.Rest(Owner);
    }

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 2);
        Upgrade("CalculationExtra", 1);
    }
}

public sealed class KasenTraining() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Order)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenTirelessPower>(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenTirelessPower>(choiceContext);

    protected override void OnUpgrade() => Upgrade("KasenTirelessPower", 1);
}

public sealed class KasenRideTiger() : KasenCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6), Block(6)];

    protected override bool ShouldGlowGoldInternal => Pack.Tired(this) > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        if (Pack.Tired(this) > 0)
        {
            await GainBlock(cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        Upgrade("Damage", 2);
        Upgrade("Block", 2);
    }
}

public sealed class KasenSkyEye() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue + Pack.Count(this), Owner);

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

public sealed class KasenSecondWind() : KasenCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Order)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Pack.Rest(Owner);
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

public sealed class KasenBeastTongue() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Order(choiceContext);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Block", 3);
}

public sealed class KasenPackMeal() : KasenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue + Pack.Count(this), Owner);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenHuntingInstinct() : KasenCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenHuntingPower>(3)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenHuntingPower>(choiceContext);

    protected override void OnUpgrade() => Upgrade("KasenHuntingPower", 1);
}

public sealed class KasenWholePack() : KasenCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await Pack.OrderAll(choiceContext, Owner, this);
    }

    protected override void OnUpgrade() => Upgrade("Damage", 5);
}

public sealed class KasenMountainQueen() : KasenCard(2, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenMountainPower>(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenMountainPower>(choiceContext);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenGrownDragon() : KasenCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(20), Vulnerable(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await InflictAll<VulnerablePower>(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Damage", 6);
}

public sealed class KasenLightningStorm() : KasenCard(1, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenStormPower>(3)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenStormPower>(choiceContext);

    protected override void OnUpgrade() => Upgrade("KasenStormPower", 1);
}

public sealed class KasenKingOfBeasts() : KasenCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => DamagePlus(12, 4, Pack.TotalLevel);

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        AttackCalculated(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade()
    {
        Upgrade("CalculationBase", 2);
        Upgrade("ExtraDamage", 1);
    }
}

public sealed class KasenHeavenlyTalons() : KasenCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(13), Block(13)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, Slash);
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Damage", 4);
        Upgrade("Block", 4);
    }
}

public sealed class KasenAbsoluteTrust() : KasenCard(2, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenTrustPower>(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<KasenTrustPower>(choiceContext);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KasenFourthPlace() : KasenCard(1, CardType.Power, CardRarity.Rare, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Level", 1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Pack.Invite(choiceContext, Owner, DynamicVars["Level"].IntValue, this);

    protected override void OnUpgrade() => Upgrade("Level", 1);
}

public sealed class KasenFinalHunt() : KasenCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6), new RepeatVar(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Slash, DynamicVars.Repeat.IntValue + Pack.Count(this));

    protected override void OnUpgrade() => Upgrade("Damage", 2);
}
