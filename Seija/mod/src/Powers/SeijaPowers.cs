using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.Powers;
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
