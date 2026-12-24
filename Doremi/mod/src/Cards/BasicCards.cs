namespace Doremi.Cards;

/// <summary>Attaque de base.</summary>
public sealed class StrikeDoremi() : DoremiCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(6)];

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

/// <summary>Défense de base.</summary>
public sealed class DefendDoremi() : DoremiCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(5)];

    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}

/// <summary>Départ : introduit la Somnolence.</summary>
public sealed class SweetDreams() : DoremiCard(1, CardType.Skill, CardRarity.Basic, TargetType.AnyEnemy, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Drowsy(6), Blk(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await GainBlock(cardPlay);
        await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("DrowsyPower", 2);
        DynamicVars.Block.UpgradeValueBy(2m);
    }
}

/// <summary>Départ : introduit Dévorer.</summary>
public sealed class BakuBite() : DoremiCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy, Tip.Dream | Tip.Devour), ITranscendenceCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9), Devour(1), new CardsVar(1)];

    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<BakuFeast>();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        if (await DevourUpTo(choiceContext))
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}
