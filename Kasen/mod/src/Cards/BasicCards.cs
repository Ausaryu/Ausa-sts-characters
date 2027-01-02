using KasenIbaraki.Rules;

namespace KasenIbaraki.Cards;

public sealed class StrikeKasen() : KasenCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => Upgrade("Damage", 3);
}

public sealed class DefendKasen() : KasenCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainBlock(cardPlay);

    protected override void OnUpgrade() => Upgrade("Block", 3);
}

/// <summary>An attack after which the arm stays on its target.</summary>
public abstract class HoldingStrike(int cost, CardRarity rarity, int damage, int grip, int damageUpgrade, int gripUpgrade)
    : KasenCard(cost, CardType.Attack, rarity, TargetType.AnyEnemy, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(damage), Grip(grip)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay, HeavyBlunt);
        await Hold(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        Upgrade("Damage", damageUpgrade);
        Upgrade("Grip", gripUpgrade);
    }
}

public sealed class KasenArmLaunch() : HoldingStrike(1, CardRarity.Basic, damage: 5, grip: 2, damageUpgrade: 2, gripUpgrade: 1);

/// <summary>What the Archaic Tooth makes of <see cref="KasenArmLaunch"/>.</summary>
public sealed class KasenArmRestored() : HoldingStrike(1, CardRarity.Ancient, damage: 12, grip: 5, damageUpgrade: 4, gripUpgrade: 2);

public sealed class KasenWhistle() : KasenCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Order(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Block", 3);
}

public sealed class KasenBeastProcession() : KasenCard(1, CardType.Skill, CardRarity.Ancient, TargetType.Self, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Pack.OrderAll(choiceContext, Owner, this);
        Pack.Rest(Owner);
        await Draw(choiceContext);
    }

    protected override void OnUpgrade() => Upgrade("Cards", 1);
}

/// <summary>Shows an animal on the screen where the player picks which one acts. Never in a deck nor in a pool.</summary>
public abstract class AnimalChoice() : KasenCard(-1, CardType.Skill, CardRarity.Token, TargetType.None)
{
    public override bool CanBeGeneratedInCombat => false;

    public override int MaxUpgradeLevel => 0;
}

public sealed class KasenTigerChoice : AnimalChoice;

public sealed class KasenEagleChoice : AnimalChoice;

public sealed class KasenRaijuChoice : AnimalChoice;

public sealed class KasenYoungDragonChoice : AnimalChoice;
