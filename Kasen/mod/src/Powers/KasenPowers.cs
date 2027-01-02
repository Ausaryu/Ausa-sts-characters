using KasenIbaraki.Cards;
using KasenIbaraki.Relics;
using KasenIbaraki.Rules;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace KasenIbaraki.Powers;

public abstract class KasenPower(Term terms = Term.None, PowerStackType stackType = PowerStackType.Counter) : PowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => stackType;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Terms.HoverTips(terms);

    public virtual Task OnVowKept(PlayerChoiceContext context) => Task.CompletedTask;

    public virtual Task OnLapse(PlayerChoiceContext context) => Task.CompletedTask;

    /// <summary>An animal of the owner, or their arm obeying in its place, just acted.</summary>
    public virtual Task OnAnimalActed(PlayerChoiceContext context) => Task.CompletedTask;

    protected Task Hurt(PlayerChoiceContext context, IEnumerable<Creature> targets, decimal damage) =>
        CreatureCmd.Damage(context, targets.ToList(), damage, ValueProp.Unpowered, Owner);

    protected Task GainOwn<TPower>(PlayerChoiceContext context, decimal amount)
        where TPower : PowerModel => PowerCmd.Apply<TPower>(context, Owner, amount, Owner, null);
}

/// <summary>The arm of its applier holds the owner. The amount is the Grip. See <see cref="Arm"/>.</summary>
public sealed class KasenHoldPower() : KasenPower(Term.Hold)
{
    private const int MissingArmPenalty = 2;
    private bool _hitReduced;

    public override PowerType Type => PowerType.Debuff;

    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;

    public override decimal ModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack() || dealer is null)
        {
            return 0m;
        }

        if (dealer == Owner)
        {
            return _hitReduced ? 0m : -Amount;
        }

        return dealer == Applier && !dealer.HasPower<KasenLoneArmPower>() ? -MissingArmPenalty : 0m;
    }

    public override Task AfterDamageGiven(
        PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer == Owner && props.IsPoweredAttack())
        {
            _hitReduced = true;
        }

        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
        {
            _hitReduced = false;
        }

        return Task.CompletedTask;
    }

    /// <summary>Every other debuff its applier puts on the owner tightens the arm.</summary>
    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power.Owner == Owner && power is not KasenHoldPower && amount > 0 && power.Type == PowerType.Debuff && applier == Applier)
        {
            await Arm.Tighten(choiceContext, this, 1, cardSource);
        }
    }
}

/// <summary>The next Orders, as many as the stacks, do not tire the animal.</summary>
public sealed class KasenTirelessPower() : KasenPower(Term.Order);

/// <summary>A Vow of the current turn. The amount is the size of its reward. See <see cref="Vows"/>.</summary>
public abstract class KasenVow() : KasenPower(Term.Vow)
{
    public abstract bool IsBroken { get; }

    public abstract Task Reward(PlayerChoiceContext context);

    protected IEnumerable<CardModel> Played => Vows.PlayedThisTurn(Owner.Player!);

    public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player && cardPlay.Card is not IVowCard && IsBroken)
        {
            await Vows.Break(choiceContext, Owner.Player!);
        }
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner))
        {
            return;
        }

        Flash();
        if (IsKeptAtTurnEnd)
        {
            await Vows.Keep(choiceContext, Owner.Player!, this);
        }
        else
        {
            await Vows.Break(choiceContext, Owner.Player!);
        }
    }

    protected virtual bool IsKeptAtTurnEnd => !IsBroken;
}

public sealed class KasenVowPatiencePower : KasenVow
{
    public override bool IsBroken => Played.Any(card => card.Type == CardType.Attack);

    public override Task Reward(PlayerChoiceContext context) => GainOwn<DrawCardsNextTurnPower>(context, Amount);
}

/// <summary>Judged only at the end of the turn: energy may still come back before.</summary>
public sealed class KasenVowFastingPower : KasenVow
{
    public override bool IsBroken => false;

    protected override bool IsKeptAtTurnEnd => Owner.Player!.PlayerCombatState!.Energy > 0;

    public override Task Reward(PlayerChoiceContext context) => GainOwn<EnergyNextTurnPower>(context, Amount);
}

public sealed class KasenVowSilencePower : KasenVow
{
    public const int MaxCards = 3;

    public override bool IsBroken => Played.Count() > MaxCards;

    public override Task Reward(PlayerChoiceContext context) => GainOwn<BlockNextTurnPower>(context, Amount);
}

public sealed class KasenVowPalmPower : KasenVow
{
    public override bool IsBroken => Played.Any(card => card.Type == CardType.Skill);

    public override Task Reward(PlayerChoiceContext context) => Hurt(context, CombatState.HittableEnemies, Amount);
}

public sealed class KasenVowRestraintPower : KasenVow
{
    public override bool IsBroken => Played.Count(card => card.Type == CardType.Attack) > 1;

    public override Task Reward(PlayerChoiceContext context) => GainOwn<VigorPower>(context, Amount);
}

public sealed class KasenEternalVowPower() : KasenPower(Term.Vow)
{
    public override async Task OnVowKept(PlayerChoiceContext context)
    {
        Flash();
        await GainOwn<EnergyNextTurnPower>(context, Amount);
        await GainOwn<DrawCardsNextTurnPower>(context, Amount);
    }
}

public sealed class KasenSagePower() : KasenPower(Term.Vow)
{
    public override async Task OnVowKept(PlayerChoiceContext context)
    {
        Flash();
        await GainOwn<StrengthPower>(context, Amount);
        await GainOwn<DexterityPower>(context, Amount);
    }
}

public sealed class KasenThousandPower() : KasenPower(Term.Vow)
{
    public override async Task OnVowKept(PlayerChoiceContext context)
    {
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

public sealed class KasenOniNaturePower() : KasenPower(Term.Lapse)
{
    public override async Task OnLapse(PlayerChoiceContext context)
    {
        Flash();
        await GainOwn<StrengthPower>(context, Amount);
    }
}

public sealed class KasenHuntingPower() : KasenPower(Term.Order)
{
    public override async Task OnAnimalActed(PlayerChoiceContext context)
    {
        if (Arm.Prey(Owner.Player!) is { } prey)
        {
            Flash();
            await Hurt(context, [prey], Amount);
        }
    }
}

public sealed class KasenMountainPower() : KasenPower(Term.Order)
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await GainOwn<KasenTirelessPower>(choiceContext, Amount);
        }
    }
}

public sealed class KasenStormPower() : KasenPower(Term.Order)
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        int tired = participants.Contains(Owner) ? Pack.Of(Owner.Player!).Count(animal => animal.IsTired) : 0;
        if (tired > 0)
        {
            Flash();
            await Hurt(choiceContext, CombatState.HittableEnemies, Amount * tired);
        }
    }
}

/// <summary>Read by <see cref="KasenAnimal"/>: its owner's animals act as if they had that many levels more.</summary>
public sealed class KasenTrustPower() : KasenPower(Term.Order);

/// <summary>Animals which joined for this fight only. They are not relics of the player, so they need their own rest.</summary>
public sealed class KasenFourthPlacePower() : KasenPower(Term.Order)
{
    public List<KasenAnimal> Guests { get; private set; } = [];

    protected override void AfterCloned()
    {
        base.AfterCloned();
        Guests = [];
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            Guests.ForEach(guest => guest.IsTired = false);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Read by <see cref="Arm"/> and <see cref="KasenHoldPower"/>.</summary>
public sealed class KasenLoneArmPower() : KasenPower(Term.Recall);

public sealed class KasenHundredPower() : KasenPower(Term.Hold)
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        List<Creature> targets = CombatState.HittableEnemies.Where(enemy => enemy.Powers.Any(power => power.Type == PowerType.Debuff)).ToList();
        if (player == Owner.Player && targets.Count > 0)
        {
            Flash();
            await Hurt(choiceContext, targets, Amount);
        }
    }
}
