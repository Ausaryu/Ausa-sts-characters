using MegaCrit.Sts2.Core.Factories;

namespace Doremi.Cards;

/// <summary>Dévore tout le Songe.</summary>
public sealed class DreamEating() : DoremiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Tip.Dream | Tip.Devour)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int eaten = (await DreamCmd.DevourAll(choiceContext, Owner)).Count;
        if (eaten > 0)
        {
            await Hit(choiceContext, cardPlay, eaten);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

public sealed class DreamExpress() : DoremiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedDamage(9, (card, _) => DreamscapePower.AwakenedCount(card));

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAllCalculated(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(2m);
        DynamicVars.ExtraDamage.UpgradeValueBy(1m);
    }
}

/// <summary>Ne réveille pas.</summary>
public sealed class KissGoodnight() : DoremiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Tip.Drowsy), ISilentAttack
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(15), Drowsy(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);
}

/// <summary>Multijoueur.</summary>
public sealed class SharedNightmare() : DoremiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, Tip.Terror)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8), Terror(4)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
        int players = CombatState!.Players.Count(p => p.Creature.IsAlive);
        await PowerCmd.Apply<NightTerrorPower>(choiceContext, CombatState.HittableEnemies.ToList(),
            players * DynamicVars["NightTerrorPower"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        Up("NightTerrorPower", 1);
    }
}

public sealed class NightmareUnleashed() : DoremiCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, Tip.Terror)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(16), Terror(10)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ApplyToAll<NightTerrorPower>(choiceContext);
        await HitAll(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        Up("NightTerrorPower", 4);
    }
}

public sealed class BlackSheep() : DoremiCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, Tip.Dream | Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(10), SheepCount(2)];

    public override Task OnAwaken(PlayerChoiceContext ctx) => DreamCmd.AddSheep(Owner, Value("Sheep"), PileType.Hand);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}

public sealed class FeverDream() : DoremiCard(1, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitRandom(choiceContext, cardPlay, 1 + DreamCount(this));
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>Double la Terreur nocturne.</summary>
public sealed class ButterflySupplantation() : DoremiCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, Tip.Terror)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target?.GetPower<NightTerrorPower>() is { } terror)
        {
            await PowerCmd.Apply<NightTerrorPower>(choiceContext, cardPlay.Target, terror.Amount, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class EternalSleep() : DoremiCard(2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, Tip.Dozing)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target != null)
        {
            await SleepCmd.DozeOff(choiceContext, cardPlay.Target, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class MorningLight() : DoremiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Dream)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await DreamCmd.AwakenNext(choiceContext, Owner, DreamCmd.Count(Owner));
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class DreamWithinADream() : DoremiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardModel? original = (await CardSelectCmd.FromHand(choiceContext, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1), null, this)).FirstOrDefault();
        if (original != null)
        {
            List<CardModel> copies = Enumerable.Range(0, DynamicVars.Cards.IntValue).Select(_ => original.CreateClone()).ToList();
            await CardPileCmd.AddGeneratedCardsToCombat(copies, DreamPile.Dream, Owner);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}

/// <summary>Multijoueur.</summary>
public sealed class BridgeOfDreams() : DoremiCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyAlly)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2), new EnergyVar(1)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target?.Player is { } ally)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, ally);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, ally);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}

/// <summary>Rêve toute la main.</summary>
public sealed class Hibernate() : DoremiCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(16)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await DreamCmd.Put(PileType.Hand.GetPile(Owner).Cards);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5m);
}

/// <summary>Coût X : X Moutons en main et X dans le Songe.</summary>
public sealed class HundredSheep() : DoremiCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Dream | Tip.Sheep)
{
    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        int x = ResolveEnergyXValue();
        await DreamCmd.AddSheep(Owner, x, PileType.Hand, upgraded: IsUpgraded);
        await DreamCmd.AddSheep(Owner, x, DreamPile.Dream, upgraded: IsUpgraded);
    }

    protected override void OnUpgrade() => DynamicVars.RecalculateForUpgradeOrEnchant();
}

public sealed class InsomniaCure() : DoremiCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Drowsy(12)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyToAll<DrowsyPower>(choiceContext);
    }

    protected override void OnUpgrade() => Up("DrowsyPower", 3);
}

public sealed class WishfulThinking() : DoremiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self, Tip.Dream)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        List<CardModel> choices = CardFactory.GetDistinctForCombat(Owner,
            Owner.Character.CardPool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint).Where(c => !c.EnergyCost.CostsX), 3,
            Owner.RunState.Rng.CombatCardGeneration).ToList();
        CardCmd.Upgrade(choices, CardPreviewStyle.None);
        CardModel? chosen = await CardSelectCmd.FromChooseACardScreen(choiceContext, choices, Owner, canSkip: true);
        if (chosen != null)
        {
            chosen.EnergyCost.SetThisCombat(0, reduceOnly: true);
            await CardPileCmd.AddGeneratedCardToCombat(chosen, DreamPile.Dream, Owner);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class HeavyEyelids() : DoremiPowerCard<HeavyEyelidsPower>(1, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Drowsy);

public sealed class DreamForm() : DoremiPowerCard<DreamFormPower>(2, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Dream);

public sealed class LucidDream() : DoremiPowerCard<LucidDreamPower>(1, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Dream);

public sealed class PavorNocturnus() : DoremiPowerCard<PavorPower>(2, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Terror);

public sealed class SoundSleep() : DoremiPowerCard<SoundSleepPower>(3, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Dozing);

public sealed class SleepDebt() : DoremiPowerCard<SleepDebtPower>(2, CardRarity.Rare, 2m, upgrade: 1m, tips: Tip.Drowsy);

public sealed class GoldenFleece() : DoremiPowerCard<GoldenFleecePower>(2, CardRarity.Rare, 4m, upgrade: 2m, tips: Tip.Sheep);

public sealed class InsatiableBaku() : DoremiPowerCard<InsatiableBakuPower>(2, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Dream | Tip.Devour);

public sealed class DeepDreamer() : DoremiPowerCard<DeepDreamerPower>(2, CardRarity.Rare, 2m, upgrade: 1m, tips: Tip.Dream);

public sealed class DreamSelf() : DoremiPowerCard<DreamSelfPower>(2, CardRarity.Rare, 1m, cheaper: true, tips: Tip.Dream);

public sealed class Reverie() : DoremiPowerCard<ReveriePower>(1, CardRarity.Rare, 1m, upgrade: 1m, tips: Tip.Dream);

public sealed class HauntedNights() : DoremiPowerCard<HauntedNightsPower>(2, CardRarity.Rare, 5m, upgrade: 2m, tips: Tip.Terror);
