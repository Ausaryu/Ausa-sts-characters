using SeijaKijin.Rules;

namespace SeijaKijin.Cards;

/// <summary>
/// A card with two faces of the same cost, type and target. It reads the sense of its owner when it is played, applies the
/// face for it, then flips its owner. A replay reads the sense again, so it applies the other face.
/// </summary>
public abstract class TwoFacedCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : SeijaCard(cost, type, rarity, target, Term.TwoFaced)
{
    /// <summary>The face being applied, when it is not the one for the sense.</summary>
    private bool? _applied;

    private bool _contrary;

    /// <summary>Whether this card reads the sense backwards for the rest of the combat.</summary>
    public bool IsContrary => _contrary;

    public bool ShowsReversed => _applied ?? (Sense.IsReversed(this) != _contrary);

    protected override bool ShouldGlowGoldInternal => ShowsReversed;

    public void TurnContrary()
    {
        AssertMutable();
        _contrary = !_contrary;
        Sense.RefreshHand(Owner);
    }

    protected abstract Task PlayUpright(PlayerChoiceContext context, CardPlay play);

    protected abstract Task PlayReversed(PlayerChoiceContext context, CardPlay play);

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool reversed = ShowsReversed;
        bool both = Owner.Creature.GetPower<SeijaTwoFacesPower>()?.TryUse() ?? false;
        if (!both && Owner.Creature.GetPower<SeijaDoubleAgentPower>() is { } agent)
        {
            both = true;
            await PowerCmd.Decrement(agent);
        }

        try
        {
            await Apply(reversed, choiceContext, cardPlay);
            if (both && !CombatManager.Instance.IsOverOrEnding)
            {
                await Apply(!reversed, choiceContext, cardPlay);
            }
        }
        finally
        {
            _applied = null;
        }

        await Sense.Flip(choiceContext, Owner, this);
    }

    private Task Apply(bool reversed, PlayerChoiceContext context, CardPlay play)
    {
        _applied = reversed;
        return reversed ? PlayReversed(context, play) : PlayUpright(context, play);
    }

    /// <summary>Damage which differs by face. The texts show <c>CalculationBase</c> and <c>Back</c>, and in combat <c>CalculatedDamage</c>.</summary>
    protected static IEnumerable<DynamicVar> DamageFaces(decimal upright, decimal reversed) =>
    [
        new CalculationBaseVar(upright),
        new ExtraDamageVar(reversed - upright),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => Face(card)),
        new DynamicVar("Back", reversed),
    ];

    /// <summary>Block which differs by face: as <see cref="DamageFaces"/>, with <c>CalculatedBlock</c>.</summary>
    protected static IEnumerable<DynamicVar> BlockFaces(decimal upright, decimal reversed) =>
    [
        new CalculationBaseVar(upright),
        new CalculationExtraVar(reversed - upright),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier((card, _) => Face(card)),
        new DynamicVar("Back", reversed),
    ];

    protected void UpgradeFaces(decimal upright, decimal reversed)
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(upright);
        DynamicVars["Back"].UpgradeValueBy(reversed);
        if (reversed != upright)
        {
            DynamicVars[Type == CardType.Attack ? "ExtraDamage" : "CalculationExtra"].UpgradeValueBy(reversed - upright);
        }
    }

    private static int Face(CardModel card) => card is TwoFacedCard { ShowsReversed: true } ? 1 : 0;
}
