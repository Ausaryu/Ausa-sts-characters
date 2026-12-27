namespace Doremi.Cards;

public sealed class PillowThrow() : DoremiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(8), Drowsy(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        Up("DrowsyPower", 1);
    }
}

/// <summary>Va dans le Songe.</summary>
public sealed class ButterflyNeedle() : DoremiCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(5)];

    protected override CardLocation GetResultLocationForCardPlay() => IntoDream(base.GetResultLocationForCardPlay());

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

public sealed class ScarletNightmare() : DoremiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Terror)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(7), Terror(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await ApplyTo<NightTerrorPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        Up("NightTerrorPower", 2);
    }
}

public sealed class RamCharge() : DoremiCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(15), SheepCount(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await DreamCmd.AddSheep(Owner, Value("Sheep"), PileType.Hand);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}

public sealed class OchreConfusion() : DoremiCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(6), Drowsy(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
        await ApplyToAll<DrowsyPower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        Up("DrowsyPower", 1);
    }
}

public sealed class RudeAwakening() : DoremiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Dozing)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(9), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool dozing = SleepCmd.IsDozing(cardPlay.Target);
        await Hit(choiceContext, cardPlay);
        if (dozing)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

public sealed class DreamShard() : DoremiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(10), Dream(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        await DreamFromHand(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

public sealed class CreepingBullet() : DoremiCard(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(4), new RepeatVar(3), Drowsy(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        for (int i = 0; i < DynamicVars.Repeat.IntValue && !CombatManager.Instance.IsOverOrEnding; i++)
        {
            Creature? target = Owner.RunState.Rng.CombatTargets.NextItem(CombatState!.HittableEnemies);
            if (target == null)
            {
                break;
            }
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).WithRandomEffect(this).Targeting(target).Execute(choiceContext);
            await ApplyTo<DrowsyPower>(choiceContext, target);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Repeat.UpgradeValueBy(1m);
}

public sealed class IndigoWave() : DoremiCard(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, Tip.Terror)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(11), Terror(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HitAll(choiceContext, cardPlay);
        await ApplyToAll<NightTerrorPower>(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        Up("NightTerrorPower", 1);
    }
}

public sealed class Nibble() : DoremiCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, Tip.Dream | Tip.Devour)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(5), Devour(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        if (await DevourUpTo(choiceContext) && cardPlay.Target is { IsAlive: true })
        {
            await Hit(choiceContext, cardPlay);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

public sealed class CountSheep() : DoremiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Dream | Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(7), SheepCount(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await GainBlock(cardPlay);
        await DreamCmd.AddSheep(Owner, Value("Sheep"), DreamPile.Dream);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}

public sealed class Nap() : DoremiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(9), Dream(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await DreamFromHand(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}

public sealed class Lullaby() : DoremiCard(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Drowsy(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyToAll<DrowsyPower>(choiceContext);
    }

    protected override void OnUpgrade() => Up("DrowsyPower", 2);
}

public sealed class SleepyPowder() : DoremiCard(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Drowsy(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade() => Up("DrowsyPower", 2);
}

public sealed class BedtimeStory() : DoremiCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, Tip.Drowsy | Tip.Terror)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Drowsy(4), Terror(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await ApplyTo<NightTerrorPower>(choiceContext, cardPlay.Target);
        await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        Up("DrowsyPower", 1);
        Up("NightTerrorPower", 2);
    }
}

public sealed class WarmBlanket() : DoremiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Dozing)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(8), new BlockVar("Bonus", 4m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (CombatState!.HittableEnemies.Any(SleepCmd.IsDozing))
        {
            await CreatureCmd.GainBlock(Owner.Creature, (BlockVar)DynamicVars["Bonus"], cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        Up("Bonus", 2);
    }
}

public sealed class Daydream() : DoremiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Dream)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3), Dream(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        await DreamFromHand(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}

public sealed class MidnightSnack() : DoremiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Dream | Tip.Devour)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(6), Devour(2), new BlockVar("Bonus", 3m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        int eaten = (await DreamCmd.Devour(choiceContext, Owner, Value("Devour"))).Count;
        for (int i = 0; i < eaten; i++)
        {
            await CreatureCmd.GainBlock(Owner.Creature, (BlockVar)DynamicVars["Bonus"], cardPlay);
        }
    }

    protected override void OnUpgrade() => Up("Bonus", 2);
}

public sealed class WoolGathering() : DoremiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self, Tip.Dream | Tip.Sheep)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [SheepCount(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await DreamCmd.AddSheep(Owner, Value("Sheep"), DreamPile.Dream);
    }

    protected override void OnUpgrade() => Up("Sheep", 1);
}

public sealed class TuckIn() : DoremiCard(2, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, Tip.Drowsy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(13), Drowsy(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await ApplyTo<DrowsyPower>(choiceContext, cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        Up("DrowsyPower", 2);
    }
}
