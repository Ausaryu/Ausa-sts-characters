using MegaCrit.Sts2.Core.Entities.Powers;
using SeijaKijin.Cards;
using SeijaKijin.Rules;

namespace SeijaKijin.Powers;

public abstract class SeijaPower(Term terms = Term.None, PowerStackType stackType = PowerStackType.Counter) : PowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => stackType;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Terms.HoverTips(terms);

    /// <summary>The owner just turned over, for the <paramref name="flips"/>th time this turn. It must not flip them again.</summary>
    public virtual Task OnFlipped(PlayerChoiceContext context, int flips) => Task.CompletedTask;
}

/// <summary>The owner is Reversed as long as they have it. See <see cref="Sense"/>.</summary>
public sealed class SeijaReversedPower() : SeijaPower(Term.TwoFaced, PowerStackType.Single);

public sealed class SeijaAmanojakuPower() : SeijaPower(Term.Flip)
{
    public override async Task OnFlipped(PlayerChoiceContext context, int flips)
    {
        if (Owner.Player!.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies) is { } target)
        {
            Flash();
            await CreatureCmd.Damage(context, target, Amount, ValueProp.Unpowered, Owner);
        }
    }
}

public sealed class SeijaContradictionPower() : SeijaPower(Term.Flip)
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner))
        {
            return;
        }

        Flash();
        if (Sense.IsReversed(Owner.Player!))
        {
            await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies.ToList(), Amount, ValueProp.Unpowered, Owner);
        }
        else
        {
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        }
    }
}

public sealed class SeijaRebellionPower() : SeijaPower(Term.Flip)
{
    private const int NeededFlips = 3;

    public override async Task OnFlipped(PlayerChoiceContext context, int flips)
    {
        if (flips == NeededFlips)
        {
            Flash();
            await PlayerCmd.GainEnergy(Amount, Owner.Player!);
            await CardPileCmd.Draw(context, Amount, Owner.Player!);
        }
    }
}

/// <summary>Used by <see cref="TwoFacedCard"/>.</summary>
public sealed class SeijaTwoFacesPower() : SeijaPower(Term.TwoFaced)
{
    private int _usedThisTurn;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            _usedThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    /// <summary>True for the first cards of the turn, as many as the stacks.</summary>
    public bool TryUse()
    {
        if (_usedThisTurn >= Amount)
        {
            return false;
        }

        _usedThisTurn++;
        Flash();
        return true;
    }
}

public sealed class SeijaGensokyoOverturnedPower() : SeijaPower(Term.Flip)
{
    public override async Task OnFlipped(PlayerChoiceContext context, int flips)
    {
        if (flips == 1)
        {
            Flash();
            await PowerCmd.Apply<StrengthPower>(context, Owner, Amount, Owner, null);
            await PowerCmd.Apply<DexterityPower>(context, Owner, Amount, Owner, null);
        }
    }
}

public sealed class SeijaStatusQuoPower() : SeijaPower(Term.Flip)
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner) && Sense.FlipsThisTurn(Owner.Player!) == 0)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        }
    }
}

public sealed class SeijaPendulumPower() : SeijaPower(Term.Flip)
{
    private const int NeededFlips = 2;

    public override async Task OnFlipped(PlayerChoiceContext context, int flips)
    {
        if (flips == NeededFlips)
        {
            Flash();
            await CardPileCmd.Draw(context, Amount, Owner.Player!);
        }
    }
}

/// <summary>Block for each card which cost no energy.</summary>
public sealed class SeijaLawOfTheSmallPower() : SeijaPower
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player && cardPlay.Resources.EnergySpent == 0)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        }
    }
}

/// <summary>Used by <see cref="TwoFacedCard"/>.</summary>
public sealed class SeijaDoubleAgentPower() : SeijaPower(Term.TwoFaced);

public sealed class SeijaMomentumPower() : SeijaPower(Term.Flip)
{
    public override async Task OnFlipped(PlayerChoiceContext context, int flips)
    {
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>Strikes back at everyone each time its owner is debuffed, even by themselves.</summary>
public sealed class SeijaSpitePower() : SeijaPower
{
    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power.Owner == Owner && amount > 0 && power.Type == PowerType.Debuff)
        {
            Flash();
            await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies.ToList(), Amount, ValueProp.Unpowered, Owner);
        }
    }
}

public sealed class SeijaStubbornnessPower() : SeijaPower(Term.Flip)
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner) && Sense.FlipsThisTurn(Owner.Player!) == 0)
        {
            Flash();
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner, Amount, Owner, null);
        }
    }
}

public sealed class SeijaImmovablePower() : SeijaPower(Term.Flip)
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner) && Sense.FlipsThisTurn(Owner.Player!) == 0)
        {
            Flash();
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
        }
    }
}

/// <summary>The first cards of each turn, as many as the stacks, cost nothing.</summary>
public sealed class SeijaAnarchyPower() : SeijaPower
{
    private int _playedThisTurn;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            _playedThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        bool free = card.Owner == Owner.Player && _playedThisTurn < Amount && originalCost > 0;
        modifiedCost = free ? 0 : originalCost;
        return free;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player && !cardPlay.IsAutoPlay && cardPlay.PlayIndex == 0)
        {
            _playedThisTurn++;
        }

        return Task.CompletedTask;
    }
}

public sealed class SeijaHourglassPower() : SeijaPower(Term.Flip, PowerStackType.Single)
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await Sense.Flip(choiceContext, player);
        }
    }
}

public sealed class SeijaFromBelowPower() : SeijaPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await DrawPile.TakeFromBottom(choiceContext, player, Amount);
        }
    }
}

/// <summary>Weak, Vulnerable and Frail do the opposite of what they should to the owner: +25% damage, -25% taken, +25% Block.</summary>
public sealed class SeijaMirrorWorldPower() : SeijaPower(Term.None, PowerStackType.Single)
{
    private const decimal FromLessToMore = 1.25m / 0.75m;
    private const decimal FromMoreToLess = 0.75m / 1.5m;

    public override decimal ModifyDamageMultiplicative(
        Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack())
        {
            return 1m;
        }

        decimal factor = dealer == Owner && Owner.HasPower<WeakPower>() ? FromLessToMore : 1m;
        return target == Owner && Owner.HasPower<VulnerablePower>() ? factor * FromMoreToLess : factor;
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredCardOrMonsterMoveBlock() && Owner.HasPower<FrailPower>() ? FromLessToMore : 1m;
}

/// <summary>Strikes when a card costs less than the one played before it this turn.</summary>
public sealed class SeijaPeckingOrderPower() : SeijaPower
{
    private int _lastCost;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            _lastCost = 0;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner.Player || cardPlay.PlayIndex > 0)
        {
            return;
        }

        int cost = cardPlay.Resources.EnergyValue;
        bool lower = cost < _lastCost;
        _lastCost = cost;
        if (lower && Owner.Player!.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies) is { } target)
        {
            Flash();
            await CreatureCmd.Damage(choiceContext, target, Amount, ValueProp.Unpowered, Owner);
        }
    }
}

/// <summary>The enemies photographed by <see cref="SeijaTenguCamera"/> lose Strength for the turn.</summary>
public sealed class SeijaTenguCameraPower : TemporaryStrengthPower
{
    public override AbstractModel OriginModel => ModelDb.Card<SeijaTenguCamera>();

    protected override bool IsPositive => false;
}
