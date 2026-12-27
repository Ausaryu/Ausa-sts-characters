namespace Momiji.Cards;

public sealed class BlindTiger() : PieceCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(13), Scent(3), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<FlyingStag>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<ScentPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
    }
}

public sealed class Bishop() : PieceCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<DragonHorse>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class Rook() : PieceCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(17), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<DragonKing>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 5);
    }
}

public sealed class GoForTheThroat() : MomijiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedDamage(9, (_, target) => target?.GetPowerAmount<ScentPower>() ?? 0, 2);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitCalculated(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("ExtraDamage", 1);
    }
}

public sealed class CounterSlash() : MomijiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedDamage(6, (card, _) => card.IsMutable ? card.Owner?.Creature.GetPowerAmount<RipostePower>() ?? 0 : 0);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitCalculated(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("CalculationBase", 4);
    }
}

public sealed class RunDown() : MomijiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool scented = cardPlay.Target?.HasPower<ScentPower>() ?? false;
        await Hit(choiceContext, cardPlay);
        if (scented)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

/// <summary>Coût X.</summary>
public sealed class RelentlessHunt() : MomijiCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(5)];

    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, ResolveEnergyXValue() + 1);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 2);
    }
}

public sealed class CliffDive() : MomijiCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(20)];

    public override Task OnSpottedDrawn(PlayerChoiceContext ctx)
    {
        EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
        InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 6);
    }
}

public sealed class CleanCut() : MomijiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedDamage(7, (card, _) => OtherSpotted(card), 3);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitCalculated(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("ExtraDamage", 1);
    }
}

public sealed class Check() : MomijiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Advance)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8), Advance(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        foreach (PieceCard piece in PromotionCmd.PiecesInHand(Owner))
        {
            await PromotionCmd.Advance(choiceContext, piece, Value("Advance"));
        }
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
    }
}

public sealed class RendingCuts() : MomijiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(6), new PowerVar<VulnerablePower>(2m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, 2);
        await ApplyTo<VulnerablePower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 2);
    }
}

public sealed class TakeAim() : MomijiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Spotted)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (CardModel card in PileType.Hand.GetPile(Owner).Cards.ToList())
        {
            ScoutCmd.Spot(card);
        }
        await Cast();
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
    }
}

public sealed class LookoutPost() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Scout)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Scout(4), Blk(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int kept = (await DoScout(choiceContext)).Count;
        for (int i = 0; i < kept; i++)
        {
            await GainBlock(cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Block", 1);
    }
}

/// <summary>Double le Flair.</summary>
public sealed class FreshTrail() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Scent)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target?.GetPower<ScentPower>() is { } scent)
        {
            await PowerCmd.Apply<ScentPower>(choiceContext, cardPlay.Target, scent.Amount, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class Encircle() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Scent(4), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyToAll<ScentPower>(choiceContext);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("ScentPower", 2);
    }
}

/// <summary>Double la Riposte.</summary>
public sealed class MirrorGuard() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (Owner.Creature.GetPower<RipostePower>() is { } riposte)
        {
            await PowerCmd.Apply<RipostePower>(choiceContext, Owner.Creature, riposte.Amount, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Block", 4);
    }
}

public sealed class DigIn() : MomijiCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(12), Riposte(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Guard(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 3);
        Up("RipostePower", 3);
    }
}

public sealed class Feint() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(2m), Riposte(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyTo<WeakPower>(choiceContext, cardPlay.Target);
        await Guard(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("WeakPower", 1);
        Up("RipostePower", 2);
    }
}

public sealed class ThinkAhead() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Energy.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        Up("Cards", 1);
    }
}

public sealed class Sacrifice() : MomijiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Promote)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardModel? card = (await CardSelectCmd.FromHand(choiceContext, Owner, new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1), null, this)).FirstOrDefault();
        if (card == null)
        {
            return;
        }
        bool piece = card is PieceCard or PromotedCard;
        await CardCmd.Exhaust(choiceContext, card);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        if (piece)
        {
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Cards", 1);
    }
}

/// <summary>Remet en jeu une Pièce de la défausse.</summary>
public sealed class PieceDrop() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Promote)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardModel? card = (await CardSelectCmd.FromCombatPile(choiceContext, PileType.Discard.GetPile(Owner), Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), c => c is PieceCard or PromotedCard)).FirstOrDefault();
        if (card != null)
        {
            await CardPileCmd.Add(card, PileType.Hand);
            card.EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
            card.InvokeEnergyCostChanged();
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class OpeningMoves() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Pawn | Tip.Promote)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => DynamicVars.RecalculateForUpgradeOrEnchant();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        List<CardModel> pawns = Enumerable.Range(0, DynamicVars.Cards.IntValue).Select(_ => (CardModel)CombatState!.CreateCard<Pawn>(Owner)).ToList();
        if (IsUpgraded)
        {
            CardCmd.Upgrade(pawns, CardPreviewStyle.None);
        }
        await CardPileCmd.AddGeneratedCardsToCombat(pawns, PileType.Hand, Owner);
    }
}

public sealed class PromotionZone() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Promote)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if ((await CardSelectCmd.FromHand(choiceContext, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1), c => c is PieceCard, this)).FirstOrDefault() is PieceCard piece)
        {
            CardModel? form = await PromotionCmd.Promote(choiceContext, piece);
            if (form?.Pile?.Type == PileType.Hand)
            {
                form.EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
                form.InvokeEnergyCostChanged();
            }
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class SignalFire() : MomijiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new CardsVar(2)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override bool ShouldGlowGoldInternal => IsSpotted;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool spotted = IsSpotted;
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        if (spotted)
        {
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Cards", 1);
    }
}

public sealed class Perimeter() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedBlock(6, (card, _) => OtherSpotted(card), 3);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.CalculatedBlock.Calculate(cardPlay.Target), DynamicVars.CalculatedBlock.Props, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("CalculationBase", 3);
    }
}

public sealed class FieldDressing() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(4m), Blk(4)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Heal", 2);
    }
}

/// <summary>Multijoueur.</summary>
public sealed class SharedWatch() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(6), Riposte(3)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        foreach (Creature ally in CombatState!.PlayerCreatures.Where(c => c.IsAlive).ToList())
        {
            await CreatureCmd.GainBlock(ally, DynamicVars.Block, cardPlay);
            await ApplyTo<RipostePower>(choiceContext, ally);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Block", 2);
        Up("RipostePower", 1);
    }
}

/// <summary>Multijoueur.</summary>
public sealed class MarkThePrey() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Scent(3)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target != null)
        {
            int players = CombatState!.Players.Count(p => p.Creature.IsAlive);
            await PowerCmd.Apply<ScentPower>(choiceContext, cardPlay.Target, players * DynamicVars["ScentPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        Up("ScentPower", 1);
    }
}

public sealed class Vigilance() : MomijiPowerCard<VigilancePower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Scout);

public sealed class BloodTrail() : MomijiPowerCard<BloodTrailPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Scent);

public sealed class GuardStance() : MomijiPowerCard<GuardStancePower>(1, CardRarity.Uncommon, 3m, upgrade: 2m, tips: Tip.Riposte);

public sealed class SharpEyes() : MomijiPowerCard<SharpEyesPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Spotted);

public sealed class HuntingInstinct() : MomijiPowerCard<HuntingInstinctPower>(1, CardRarity.Uncommon, 4m, upgrade: 2m, tips: Tip.Spotted);

public sealed class PackLeader() : MomijiPowerCard<PackLeaderPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Scent);

public sealed class ShogiPassion() : MomijiPowerCard<ShogiPassionPower>(1, CardRarity.Uncommon, 1m, cheaper: true, tips: Tip.Promote);

public sealed class MapleAegis() : MomijiPowerCard<MapleAegisPower>(1, CardRarity.Uncommon, 3m, upgrade: 1m, tips: Tip.Riposte);

public sealed class MarkedTerritory() : MomijiPowerCard<MarkedTerritoryPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Scent);

public sealed class ChangingGuard() : MomijiPowerCard<ChangingGuardPower>(1, CardRarity.Uncommon, 3m, upgrade: 1m, tips: Tip.Riposte)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
}

/// <summary>Lire le plateau : la prochaine Attaque ou Compétence jouée ce tour est jouée deux fois. Améliorée : Conservée.</summary>
public sealed class ReadTheBoard() : MomijiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Replay", 1m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => base.ExtraHoverTips.Append(HoverTipFactory.Static(StaticHoverTip.ReplayStatic));

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ReadTheBoardPower>(choiceContext, Owner.Creature, Value("Replay"), Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
