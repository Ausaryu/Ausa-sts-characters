namespace Momiji.Cards;

/// <summary>Ancienne : version transcendée de Premier sang.</summary>
public sealed class RavineHunt() : MomijiCard(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(14), Scent(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<ScentPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
        Up("ScentPower", 3);
    }
}

public sealed class MountainPass() : MomijiPowerCard<MountainPassPower>(3, CardRarity.Ancient, 3m, upgrade: 1m, tips: Tip.Scout | Tip.Riposte | Tip.Scent), ITomeCard;

public sealed class Tokin() : PromotedCard(0, CardType.Attack, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9), new CardsVar(1)];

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

public sealed class WhiteHorse() : PromotedCard(1, CardType.Attack, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(13)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
    }
}

public sealed class VerticalMover() : PromotedCard(1, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(14)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 4);
    }
}

public sealed class SideMover() : PromotedCard(1, CardType.Skill, TargetType.Self, Tip.Scout)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(9), Scout(3), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await DoScout(choiceContext);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 4);
    }
}

public sealed class FlyingStag() : PromotedCard(2, CardType.Attack, TargetType.AnyEnemy, Tip.Scent)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(20), Scent(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<ScentPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 6);
    }
}

public sealed class DragonHorse() : PromotedCard(1, CardType.Attack, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(13), Blk(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
        await GainBlock(cardPlay);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 4);
    }
}

public sealed class DragonKing() : PromotedCard(2, CardType.Attack, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(28), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 7);
    }
}

public sealed class Lion() : PromotedCard(1, CardType.Attack, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(11), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, 2);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 3);
    }
}

public sealed class FreeKing() : PromotedCard(2, CardType.Attack, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(22), new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        Up("Damage", 6);
    }
}

public sealed class CrownPrince() : PromotedCard(1, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(13), new CardsVar(2), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade()
    {
        Up("Block", 4);
    }
}
