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
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3), new EnergyVar(2)];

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
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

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

public sealed class SeijaLooter() : TwoFacedCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(12, 5), new EnergyVar(1)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play, Blunt);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }

    protected override void OnUpgrade() => UpgradeFaces(4, 3);
}

/// <summary>Spends X to hit and flip X times.</summary>
public sealed class SeijaSpinningTop() : SeijaCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Flip)
{
    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int spins = ResolveEnergyXValue();
        for (int i = 0; i < spins; i++)
        {
            await Attack(choiceContext, cardPlay);
            await Sense.Flip(choiceContext, Owner, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeijaStealTheCrown() : SeijaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(15), new PowerVar<StrengthPower>(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        int strength = cardPlay.Target!.GetPowerAmount<StrengthPower>();
        await StealStrength(choiceContext, cardPlay.Target!, Math.Min(strength, DynamicVars.Strength.IntValue));
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

public sealed class SeijaTurncoat() : TwoFacedCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(8), Block(11)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<VigorPower>()];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => Gain<VigorPower>(context);

    protected override Task PlayReversed(PlayerChoiceContext context, CardPlay play) => GainBlock(play);

    protected override void OnUpgrade()
    {
        DynamicVars["VigorPower"].UpgradeValueBy(3);
        DynamicVars.Block.UpgradeValueBy(3);
    }
}

public sealed class SeijaBadFaith() : TwoFacedCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. BlockFaces(18, 10), new PowerVar<WeakPower>(2)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => GainCalculatedBlock(play);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await GainCalculatedBlock(play);
        await InflictAll<WeakPower>(context);
    }

    protected override void OnUpgrade() => UpgradeFaces(5, 4);
}

/// <summary>The draw pile and the discard pile trade places.</summary>
public sealed class SeijaInsideOut() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        List<CardModel> drawn = [.. PileType.Draw.GetPile(Owner).Cards], discarded = [.. PileType.Discard.GetPile(Owner).Cards];
        await CardPileCmd.Add(drawn, PileType.Discard, skipVisuals: true);
        await CardPileCmd.Add(discarded, PileType.Draw, CardPilePosition.Random, skipVisuals: true);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class SeijaBlameShift() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<FrailPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Shift<WeakPower>(choiceContext, cardPlay.Target!);
        await Shift<VulnerablePower>(choiceContext, cardPlay.Target!);
        await Shift<FrailPower>(choiceContext, cardPlay.Target!);
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);

    private async Task Shift<TPower>(PlayerChoiceContext context, Creature target)
        where TPower : PowerModel
    {
        int amount = Owner.Creature.GetPowerAmount<TPower>();
        if (amount > 0)
        {
            await PowerCmd.Remove<TPower>(Owner.Creature);
            await PowerCmd.Apply<TPower>(context, target, amount, Owner.Creature, this);
        }
    }
}

public sealed class SeijaDregs() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await TakeFromBottom(choiceContext, DynamicVars.Cards.IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class SeijaReadBackwards() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await CardPileCmd.AutoPlayFromDrawPile(choiceContext, Owner, 1, CardPilePosition.Bottom, forceExhaust: false);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaMirrorTrap() : TwoFacedCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. BlockFaces(10, 6), new PowerVar<ReflectPower>(1)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => GainCalculatedBlock(play);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await GainCalculatedBlock(play);
        await Gain<ReflectPower>(context);
    }

    protected override void OnUpgrade() => UpgradeFaces(3, 3);
}

public sealed class SeijaBackwash() : TwoFacedCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(9, 5), Block(4)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        int enemies = CombatState!.HittableEnemies.Count;
        await AttackCalculated(context, play);
        for (int i = 0; i < enemies; i++)
        {
            await GainBlock(play);
        }
    }

    protected override void OnUpgrade()
    {
        UpgradeFaces(3, 2);
        DynamicVars.Block.UpgradeValueBy(1);
    }
}

public sealed class SeijaVertigo() : TwoFacedCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<WeakPower>(2), new PowerVar<VulnerablePower>(2), new CardsVar(1)];

    protected override async Task PlayUpright(PlayerChoiceContext context, CardPlay play)
    {
        await Inflict<WeakPower>(context, play.Target!);
        await Draw(context);
    }

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await Inflict<VulnerablePower>(context, play.Target!);
        await Draw(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Weak.UpgradeValueBy(1);
        DynamicVars.Vulnerable.UpgradeValueBy(1);
    }
}

public sealed class SeijaPlungingDive() : TwoFacedCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. DamageFaces(19, 11), new PowerVar<VulnerablePower>(2)];

    protected override Task PlayUpright(PlayerChoiceContext context, CardPlay play) => AttackCalculated(context, play, HeavyBlunt);

    protected override async Task PlayReversed(PlayerChoiceContext context, CardPlay play)
    {
        await AttackCalculated(context, play);
        await Inflict<VulnerablePower>(context, play.Target!);
    }

    protected override void OnUpgrade() => UpgradeFaces(6, 4);
}

public sealed class SeijaRabble() : SeijaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(5),
        new ExtraDamageVar(3),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => OtherCardsInHand(card).Count(c => HasRank(c) && Rank(c) <= 1)),
    ];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => AttackCalculated(choiceContext, cardPlay, Blunt);

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(1);
}

public sealed class SeijaRecoil() : SeijaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(17), new PowerVar<VulnerablePower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await Inflict<VulnerablePower>(choiceContext, Owner.Creature);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

/// <summary>Goes to the bottom of the draw pile, where other cards can fetch it back.</summary>
public sealed class SeijaBoomerang() : SeijaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(11)];

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (card == this && cardLocation.pileType == PileType.Discard)
        {
            cardLocation.pileType = PileType.Draw;
            cardLocation.position = CardPilePosition.Bottom;
        }

        return cardLocation;
    }

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Grows in hand at the end of each turn without a flip.</summary>
public sealed class SeijaLongGrudge() : SeijaCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(14), new DynamicVar("Growth", 6)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (Pile?.Type == PileType.Hand && participants.Contains(Owner.Creature) && Sense.FlipsThisTurn(Owner) == 0)
        {
            DynamicVars.Damage.BaseValue += DynamicVars["Growth"].BaseValue;
        }

        return Task.CompletedTask;
    }

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay, HeavyBlunt);

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Growth"].UpgradeValueBy(2);
    }
}

public sealed class SeijaCorneredRat() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(8), new EnergyVar(1), new CardsVar(1)];

    protected override bool ShouldGlowGoldInternal => IsCornered(Owner.Creature);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (IsCornered(Owner.Creature))
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);

    private static bool IsCornered(Creature creature) => creature.CurrentHp * 2 <= creature.MaxHp;
}

public sealed class SeijaFalseSurrender() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(14), new PowerVar<WeakPower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Inflict<WeakPower>(choiceContext, Owner.Creature);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

public sealed class SeijaTopsyTurvy() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        List<CardModel> hand = [.. PileType.Hand.GetPile(Owner).Cards];
        await CardCmd.Discard(choiceContext, hand);
        await TakeFromBottom(choiceContext, hand.Count);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeijaDoubleAgent() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.TwoFaced)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SeijaDoubleAgentPower>(1)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Gain<SeijaDoubleAgentPower>(choiceContext);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Adds a copy of a two-faced card which reads the sense the other way round.</summary>
public sealed class SeijaMirrorImage() : SeijaCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Term.TwoFaced)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (!PileType.Hand.GetPile(Owner).Cards.Any(card => card is TwoFacedCard))
        {
            return;
        }

        CardSelectorPrefs prefs = new(new LocString("card_selection", "SEIJA_TO_MIRROR"), 1);
        IEnumerable<CardModel> chosen = await CardSelectCmd.FromHand(choiceContext, Owner, prefs, card => card is TwoFacedCard, this);
        foreach (TwoFacedCard card in chosen.OfType<TwoFacedCard>().ToList())
        {
            TwoFacedCard image = (TwoFacedCard)card.CreateClone();
            image.TurnContrary();
            await CardPileCmd.AddGeneratedCardToCombat(image, PileType.Hand, Owner);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
