using MegaCrit.Sts2.Core.Factories;

namespace Momiji.Cards;

public sealed class Kirin() : PieceCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(10), new CardsVar(1), Promotion(1)];

    public override CardModel PromotedForm => ModelDb.Card<Lion>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class Phoenix() : PieceCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(14), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<FreeKing>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
    }
}

public sealed class DeepWound() : MomijiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(12), Scent(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<ScentPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
        Up("ScentPower", 2);
    }
}

public sealed class SevenCuts() : MomijiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(3), new RepeatVar(7)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, DynamicVars.Repeat.IntValue);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 1);
    }
}

public sealed class Checkmate() : MomijiCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Tip.Promote)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedDamage(24, (card, _) => card.IsMutable ? card.Owner?.PlayerCombatState?.AllCards.Count(c => c is PromotedCard) ?? 0 : 0, 8);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitCalculated(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("CalculationBase", 4);
        Up("ExtraDamage", 2);
    }
}

public sealed class HuntersPatience() : MomijiCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8), new RepeatVar(3)];

    protected override bool ShouldGlowGoldInternal => IsSpotted;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, IsSpotted ? DynamicVars.Repeat.IntValue : 1);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 2);
    }
}

/// <summary>Ne réduit pas le Flair.</summary>
public sealed class ReapingArc() : MomijiCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, Tip.Scent), IKeepsScent
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

/// <summary>Multijoueur.</summary>
public sealed class JointHunt() : MomijiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(10)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, CombatState!.Players.Count(p => p.Creature.IsAlive));
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class Clairvoyance() : MomijiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (CardModel card in (await CardSelectCmd.FromCombatPile(choiceContext, PileType.Draw.GetPile(Owner), Owner, new CardSelectorPrefs(SelectionScreenPrompt, DynamicVars.Cards.IntValue))).ToList())
        {
            ScoutCmd.Spot(card);
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Cards", 1);
    }
}

public sealed class HoldThePass() : MomijiCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(18), Riposte(10)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Guard(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 5);
        Up("RipostePower", 4);
    }
}

public sealed class DrunkElephant() : PieceCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(8), new CardsVar(1), Promotion(1)];

    public override CardModel PromotedForm => ModelDb.Card<CrownPrince>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 3);
    }
}

public sealed class GeneralAssault() : MomijiCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Promote)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (PieceCard piece in new[] { PileType.Hand, PileType.Draw, PileType.Discard }
                     .SelectMany(p => p.GetPile(Owner).Cards.OfType<PieceCard>()).ToList())
        {
            await PromotionCmd.Promote(choiceContext, piece);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class GrandShogi() : MomijiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Promote)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        List<CardModel> choices = CardFactory.GetDistinctForCombat(Owner, ModelDb.CardPool<MomijiCardPool>().AllCards.Where(c => c is PieceCard),
            DynamicVars.Cards.IntValue, Owner.RunState.Rng.CombatCardGeneration)
            .Select(c => CombatState!.CreateCard(((PieceCard)c).PromotedForm, Owner)).ToList();
        CardModel? chosen = await CardSelectCmd.FromChooseACardScreen(choiceContext, choices, Owner, canSkip: true);
        if (chosen != null)
        {
            await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, Owner);
            chosen.EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
            chosen.InvokeEnergyCostChanged();
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class Quarry() : MomijiCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Times", 2m)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target?.GetPower<ScentPower>() is { } scent)
        {
            await CreatureCmd.Damage(choiceContext, cardPlay.Target, scent.Amount * Value("Times"), ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Times", 1);
    }
}

public sealed class StandVigil() : MomijiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(9)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        foreach (CardModel card in PileType.Hand.GetPile(Owner).Cards.ToList())
        {
            ScoutCmd.Spot(card);
        }
        await PowerCmd.Apply<RetainHandPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 4);
    }
}

/// <summary>Multijoueur.</summary>
public sealed class CoverAlly() : MomijiCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyAlly, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(14), Riposte(8)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target != null)
        {
            await CreatureCmd.GainBlock(cardPlay.Target, DynamicVars.Block, cardPlay);
            await ApplyTo<RipostePower>(choiceContext, cardPlay.Target);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Block", 4);
        Up("RipostePower", 2);
    }
}

public sealed class FarseeingEyes() : MomijiPowerCard<FarseeingEyesPower>(3, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Spotted);

public sealed class WhiteWolfForm() : MomijiPowerCard<WhiteWolfFormPower>(3, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Scent);

public sealed class ImmovableGuard() : MomijiPowerCard<ImmovableGuardPower>(2, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Riposte);

public sealed class HonedBlade() : MomijiPowerCard<HonedBladePower>(1, CardRarity.Rare, 3m, upgrade: 1m, tips: Tip.Riposte);

public sealed class Grandmaster() : MomijiPowerCard<GrandmasterPower>(2, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Promote);

public sealed class BloodScent() : MomijiPowerCard<BloodScentPower>(1, CardRarity.Rare, 1m, upgrade: 1m, tips: Tip.Scent);

public sealed class YaguraCastle() : MomijiPowerCard<YaguraCastlePower>(2, CardRarity.Rare, 5m, upgrade: 2m, tips: Tip.Promote);

public sealed class ApexPredator() : MomijiPowerCard<ApexPredatorPower>(1, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Scent);

public sealed class EchoingStep() : MomijiPowerCard<EchoingStepPower>(3, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Spotted);

public sealed class Retaliation() : MomijiPowerCard<RetaliationPower>(2, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Riposte);

public sealed class FallingLeaves() : MomijiPowerCard<FallingLeavesPower>(1, CardRarity.Rare, 4m, upgrade: 2m, tips: Tip.Scout);
