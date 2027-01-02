using KasenIbaraki.Cards;
using KasenIbaraki.Rules;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace KasenIbaraki.Relics;

/// <summary>Something offered at the start of each act. Taking it again raises its level.</summary>
public abstract class KasenBond(Term terms) : KasenRelic(RelicRarity.Event, terms)
{
    public const int MaxLevel = 3;
    private int _level = 1;

    public override bool ShowCounter => true;

    public override int DisplayAmount => _level;

    [SavedProperty]
    public int KasenLevel
    {
        get => _level;
        set
        {
            AssertMutable();
            _level = value;
            RefreshText();
            InvokeDisplayAmountChanged();
        }
    }

    /// <summary>The numbers of the description at the current level.</summary>
    protected virtual void RefreshText()
    {
    }
}

/// <summary>What the player gets by refusing an animal: a stronger arm for the whole run.</summary>
public sealed class KasenBandagedArm() : KasenBond(Term.Hold | Term.Recall)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Level", 1)];

    public static int LevelOf(Player player) => player.Relics.OfType<KasenBandagedArm>().FirstOrDefault()?.KasenLevel ?? 0;

    protected override void RefreshText() => DynamicVars["Level"].BaseValue = KasenLevel;
}

/// <summary>An animal acts when ordered. Its effect grows by a fixed step with each level.</summary>
public abstract class KasenAnimal(int first, int perLevel) : KasenBond(Term.Order)
{
    /// <summary>Already acted this turn.</summary>
    public bool IsTired { get; set; }

    /// <summary>How many times it acted. Only the pictures of the fight look at it.</summary>
    public int Acts { get; set; }

    public abstract CardModel ChoiceCard { get; }

    public int ActingLevel => KasenLevel + Owner.Creature.GetPowerAmount<KasenTrustPower>();

    protected int Effect => first + perLevel * (ActingLevel - 1);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Effect", first)];

    public abstract Task Act(PlayerChoiceContext context, CardModel? source);

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner)
        {
            IsTired = false;
        }

        return Task.CompletedTask;
    }

    protected override void RefreshText() => DynamicVars["Effect"].BaseValue = first + perLevel * (KasenLevel - 1);

    protected Task Hurt(PlayerChoiceContext context, IEnumerable<Creature> targets, CardModel? source) =>
        CreatureCmd.Damage(context, targets.ToList(), Effect, ValueProp.Unpowered, Owner.Creature, source, null);
}

public sealed class KasenTiger() : KasenAnimal(first: 7, perLevel: 4)
{
    public override CardModel ChoiceCard => ModelDb.Card<KasenTigerChoice>();

    public override Task Act(PlayerChoiceContext context, CardModel? source) =>
        Arm.Prey(Owner) is { } prey ? Hurt(context, [prey], source) : Task.CompletedTask;
}

public sealed class KasenEagle() : KasenAnimal(first: 6, perLevel: 3)
{
    public override CardModel ChoiceCard => ModelDb.Card<KasenEagleChoice>();

    public override Task Act(PlayerChoiceContext context, CardModel? source) =>
        CreatureCmd.GainBlock(Owner.Creature, Effect, ValueProp.Unpowered, null);
}

public sealed class KasenRaiju() : KasenAnimal(first: 4, perLevel: 3)
{
    public override CardModel ChoiceCard => ModelDb.Card<KasenRaijuChoice>();

    public override Task Act(PlayerChoiceContext context, CardModel? source) =>
        Hurt(context, Owner.Creature.CombatState!.HittableEnemies, source);
}

public sealed class KasenYoungDragon() : KasenAnimal(first: 1, perLevel: 1)
{
    public override CardModel ChoiceCard => ModelDb.Card<KasenYoungDragonChoice>();

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [.. base.ExtraHoverTips, HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    public override async Task Act(PlayerChoiceContext context, CardModel? source)
    {
        if (Arm.Prey(Owner) is { } prey)
        {
            await PowerCmd.Apply<WeakPower>(context, prey, Effect, Owner.Creature, source);
            await PowerCmd.Apply<VulnerablePower>(context, prey, Effect, Owner.Creature, source);
        }
    }
}
