namespace Doremi.Cards;

/// <summary>Va dans le Songe et se renforce à chaque réveil.</summary>
public sealed class RecurringDream() : DoremiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9), new DynamicVar("Growth", 4m)];

    protected override CardLocation GetResultLocationForCardPlay() => IntoDream(base.GetResultLocationForCardPlay());

    public override Task OnAwaken(PlayerChoiceContext ctx)
    {
        DynamicVars.Damage.BaseValue += DynamicVars["Growth"].BaseValue;
        return Task.CompletedTask;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade() => Up("Growth", 2);
}

public sealed class AzureNightmare() : DoremiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Terror)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedDamage(7, (_, target) => target?.GetPowerAmount<NightTerrorPower>() ?? 0);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitCalculated(choiceContext, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(4m);
}

public sealed class UltramarineLunatic() : DoremiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(5), new RepeatVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay, DynamicVars.Repeat.IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Repeat.UpgradeValueBy(1m);
}

/// <summary>Ne réveille pas ; frappe deux fois un ennemi Assoupi.</summary>
public sealed class Tiptoe() : DoremiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dozing), ISilentAttack
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(7)];

    protected override bool ShouldGlowGoldInternal => CombatState?.HittableEnemies.Any(SleepCmd.IsDozing) ?? false;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, SleepCmd.IsDozing(cardPlay.Target) ? 2 : 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

public sealed class BakuCrunch() : DoremiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dream | Tip.Devour)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(12), Devour(3), new ExtraDamageVar(4m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int eaten = (await DreamCmd.Devour(choiceContext, Owner, Value("Devour"))).Count;
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue + eaten * DynamicVars.ExtraDamage.BaseValue)
            .FromCard(this, cardPlay).WithEffect(this, cardPlay).Targeting(cardPlay.Target).Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars.ExtraDamage.UpgradeValueBy(2m);
    }
}

public sealed class ThunderingHerd() : DoremiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dream | Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay, 1 + DreamSheep(this));
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

public sealed class MoonlitLance() : DoremiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await DreamCmd.AwakenNext(choiceContext, Owner, DynamicVars.Cards.IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

public sealed class DreamCollapse() : DoremiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedDamage(9, (card, _) => DreamCount(card), 2);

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

public sealed class ShatteredSleep() : DoremiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dozing)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(15), new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool dozing = SleepCmd.IsDozing(cardPlay.Target);
        await Hit(choiceContext, cardPlay);
        if (dozing)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}

public sealed class SleepParalysis() : DoremiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(14), new PowerVar<WeakPower>(2m), new PowerVar<VulnerablePower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<WeakPower>(choiceContext, cardPlay.Target);
        await ApplyTo<VulnerablePower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        Up("VulnerablePower", 1);
    }
}

/// <summary>Gratuite quand elle se réveille.</summary>
public sealed class FallingDream() : DoremiCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(24)];

    public override Task OnAwaken(PlayerChoiceContext ctx)
    {
        EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
        InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);
}

/// <summary>Coût X.</summary>
public sealed class DreamBarrage() : DoremiCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(7), Drowsy(2)];

    protected override bool HasEnergyCostX => true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int times = ResolveEnergyXValue();
        for (int i = 0; i < times && cardPlay.Target is { IsAlive: true }; i++)
        {
            await Hit(choiceContext, cardPlay);
            await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        Up("DrowsyPower", 1);
    }
}

public sealed class HalfAsleep() : DoremiCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(7), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool awakened = Owner.Creature.GetPower<DreamscapePower>()?.WokeThisTurn(this) ?? false;
        await Hit(choiceContext, cardPlay);
        if (awakened)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

/// <summary>Réveille une carte au choix, gratuite.</summary>
public sealed class Lucidity() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Dream)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        IEnumerable<CardModel> cards = await CardSelectCmd.FromCombatPile(choiceContext, DreamPile.Dream.GetPile(Owner), Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1));
        foreach (CardModel card in cards.ToList())
        {
            await DreamCmd.Awaken(choiceContext, card, free: true);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class DreamJournal() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        IEnumerable<CardModel> cards = await CardSelectCmd.FromCombatPile(choiceContext, PileType.Discard.GetPile(Owner), Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, DynamicVars.Cards.IntValue));
        await DreamCmd.Put(cards);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}

public sealed class SleepingPills() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Drowsy(10)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade() => Up("DrowsyPower", 3);
}

public sealed class DeepSleep() : DoremiCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(16), Dream(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await DreamCmd.FromHand(choiceContext, Owner, Value("Dream"), this, upTo: true);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);
}

/// <summary>Déclenche la Terreur nocturne sans la réduire.</summary>
public sealed class WakingNightmare() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Terror)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target?.GetPower<NightTerrorPower>() is { } terror)
        {
            await terror.Trigger(choiceContext, fade: false);
        }
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

public sealed class WakeUpCall() : DoremiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Dozing)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        if (cardPlay.Target != null && SleepCmd.IsDozing(cardPlay.Target))
        {
            if (cardPlay.Target.GetPower<NightTerrorPower>() is { } terror)
            {
                await terror.Trigger(choiceContext, fade: false);
            }
            if (cardPlay.Target.IsAlive)
            {
                await SleepCmd.WakeUp(choiceContext, cardPlay.Target);
            }
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}

public sealed class Flock() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [SheepCount(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await DreamCmd.AddSheep(Owner, Value("Sheep"), PileType.Hand);
    }

    protected override void OnUpgrade() => Up("Sheep", 1);
}

public sealed class Shearing() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Dream | Tip.Devour | Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int sheep = (await DreamCmd.DevourAll(choiceContext, Owner, c => c is Sheep)).Count;
        for (int i = 0; i < sheep; i++)
        {
            await GainBlock(cardPlay);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);
}

public sealed class PowerNap() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(6), Dream(1), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await DreamFromHand(choiceContext);
        await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Energy.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4m);
}

public sealed class BadDream() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, Tip.Terror)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Terror(11)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyTo<NightTerrorPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade() => Up("NightTerrorPower", 4);
}

public sealed class Yawn() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Drowsy(4), new PowerVar<WeakPower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyToAll<DrowsyPower>(choiceContext);
        await ApplyToAll<WeakPower>(choiceContext);
    }

    protected override void OnUpgrade() => Up("DrowsyPower", 2);
}

public sealed class PillowFort() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => MakeCalculatedBlock(6, (card, _) => DreamCount(card), 2);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.CalculatedBlock.Calculate(cardPlay.Target), DynamicVars.CalculatedBlock.Props, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3m);
}

public sealed class Digestion() : DoremiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, Tip.Dream | Tip.Devour)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Devour(1), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int eaten = (await DreamCmd.Devour(choiceContext, Owner, Value("Devour"))).Count;
        if (eaten > 0)
        {
            await PlayerCmd.GainEnergy(eaten * DynamicVars.Energy.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade() => Up("Devour", 1);
}

/// <summary>Multijoueur.</summary>
public sealed class SharedFlock() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies, Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [SheepCount(1)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        foreach (Player player in CombatState!.Players.Where(p => p.Creature.IsAlive).ToList())
        {
            await DreamCmd.AddSheep(player, Value("Sheep"), PileType.Hand, creator: Owner);
        }
    }

    protected override void OnUpgrade() => Up("Sheep", 1);
}

/// <summary>Multijoueur.</summary>
public sealed class SlumberParty() : DoremiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(6), Drowsy(2)];

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        foreach (Creature ally in CombatState!.PlayerCreatures.Where(c => c.IsAlive).ToList())
        {
            await CreatureCmd.GainBlock(ally, DynamicVars.Block, cardPlay);
        }
        await ApplyToAll<DrowsyPower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        Up("DrowsyPower", 1);
    }
}

public sealed class BakuAppetite() : DoremiPowerCard<BakuAppetitePower>(1, CardRarity.Uncommon, 3m, upgrade: 1m, tips: Tip.Dream | Tip.Devour);

public sealed class NightmareFuel() : DoremiPowerCard<NightmareFuelPower>(1, CardRarity.Uncommon, 3m, upgrade: 2m, tips: Tip.Devour | Tip.Terror);

public sealed class SheepDog() : DoremiPowerCard<SheepDogPower>(1, CardRarity.Uncommon, 1m, tips: Tip.Sheep)
{
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class SweetSlumber() : DoremiPowerCard<SweetSlumberPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Drowsy);

public sealed class FluffyWool() : DoremiPowerCard<FluffyWoolPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Sheep);

public sealed class LightSleeper() : DoremiPowerCard<LightSleeperPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Dozing);

/// <summary>Les cartes Dévorées vont dans la défausse.</summary>
public sealed class Dreamweaver() : DoremiPowerCard<DreamweaverPower>(1, CardRarity.Uncommon, 1m, tips: Tip.Devour)
{
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

public sealed class CreepingDread() : DoremiPowerCard<CreepingDreadPower>(1, CardRarity.Uncommon, 2m, upgrade: 1m, tips: Tip.Drowsy | Tip.Terror);

public sealed class PleasantDreams() : DoremiPowerCard<PleasantDreamsPower>(1, CardRarity.Uncommon, 8m, upgrade: 3m, tips: Tip.Drowsy);

public sealed class CollectiveUnconscious() : DoremiPowerCard<CollectiveUnconsciousPower>(1, CardRarity.Uncommon, 5m, upgrade: 2m, tips: Tip.Drowsy)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
}
