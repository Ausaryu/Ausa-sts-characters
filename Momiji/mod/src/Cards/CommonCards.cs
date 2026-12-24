namespace Momiji.Cards;

public sealed class QuickJab() : MomijiCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(4), Scent(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<ScentPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 2);
        Up("ScentPower", 1);
    }
}

public sealed class WideSweep() : MomijiCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class Pounce() : MomijiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9), new CardsVar(1)];

    protected override bool ShouldGlowGoldInternal => IsSpotted;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool spotted = IsSpotted;
        await Hit(choiceContext, cardPlay);
        if (spotted)
        {
            await Draw(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class ShieldBash() : MomijiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(6), Riposte(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await Guard(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 2);
        Up("RipostePower", 2);
    }
}

public sealed class DoubleCut() : MomijiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, 2);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 2);
    }
}

public sealed class Pawn() : PieceCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(4), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<Tokin>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 2);
    }
}

public sealed class Lance() : PieceCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<WhiteHorse>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class HailOfBlows() : MomijiCard(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(3), new RepeatVar(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitRandom(choiceContext, cardPlay, DynamicVars.Repeat.IntValue);
    }

    protected override void OnUpgrade()
    {
        Up("Repeat", 1);
    }
}

public sealed class Ambush() : MomijiCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(14)];

    public override Task OnSpottedDrawn(PlayerChoiceContext ctx)
    {
        EnergyCost.AddThisTurnOrUntilPlayed(-1, reduceOnly: true);
        InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
    }
}

public sealed class HighPerch() : MomijiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Scout)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Scout(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DoScout(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Scout", 2);
    }
}

public sealed class RaiseShield() : MomijiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(7), Riposte(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Guard(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 2);
        Up("RipostePower", 2);
    }
}

public sealed class PickUpTheTrail() : MomijiCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Scent(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyTo<ScentPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("ScentPower", 2);
    }
}

public sealed class FarSight() : MomijiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Scout)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Scout(3), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DoScout(choiceContext);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Scout", 2);
    }
}

public sealed class SoundTheHorn() : MomijiCard(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Scent(3), new PowerVar<WeakPower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyToAll<ScentPower>(choiceContext);
        await ApplyToAll<WeakPower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("ScentPower", 2);
    }
}

public sealed class SilverGeneral() : PieceCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(8), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<VerticalMover>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 3);
    }
}

public sealed class CopperGeneral() : PieceCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Scout)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(5), Scout(3), Promotion(2)];

    public override CardModel PromotedForm => ModelDb.Card<SideMover>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await DoScout(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 3);
    }
}

public sealed class FallBack() : MomijiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Spotted)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(8), new DynamicVar("Bonus", 4m)];

    protected override bool ShouldGlowGoldInternal => IsSpotted;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (IsSpotted)
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars["Bonus"].BaseValue, ValueProp.Move, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        Up("Block", 2);
        Up("Bonus", 2);
    }
}

public sealed class ReadTheBoard() : MomijiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Advance)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Advance(1), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        PieceCard? piece = (await CardSelectCmd.FromHand(choiceContext, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1), c => c is PieceCard, this)).FirstOrDefault() as PieceCard;
        if (piece != null)
        {
            await PromotionCmd.Advance(choiceContext, piece, Value("Advance"));
        }
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Advance", 1);
    }
}

public sealed class MapleWall() : MomijiCard(2, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(13), Riposte(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Guard(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 4);
        Up("RipostePower", 2);
    }
}

public sealed class OnGuard() : MomijiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Riposte)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(3), Riposte(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Guard(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 2);
        Up("RipostePower", 2);
    }
}
