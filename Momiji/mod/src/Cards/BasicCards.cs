namespace Momiji.Cards;

public sealed class StrikeMomiji() : MomijiCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(6)];

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class DefendMomiji() : MomijiCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(5)];

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 3);
    }
}

/// <summary>Départ : introduit le Guet.</summary>
public sealed class MountainPatrol() : MomijiCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self, Tip.Scout)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(5), Scout(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await DoScout(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 2);
        Up("Scout", 1);
    }
}

/// <summary>Départ : introduit le Flair.</summary>
public sealed class FirstBlood() : MomijiCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy, Tip.Scent), ITranscendenceCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(6), Scent(3)];

    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<RavineHunt>();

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
