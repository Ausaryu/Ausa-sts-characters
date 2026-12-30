using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Saves.Runs;
using SeijaKijin.Cards;
using SeijaKijin.Rules;

namespace SeijaKijin.Relics;

public abstract class SeijaRelic(RelicRarity rarity, Term terms = Term.None) : RelicModel
{
    public override RelicRarity Rarity => rarity;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Terms.HoverTips(terms);

    /// <summary>The owner just turned over, for the <paramref name="flips"/>th time this turn. It must not flip them again.</summary>
    public virtual Task OnFlipped(PlayerChoiceContext context, int flips) => Task.CompletedTask;
}

/// <summary>Starter relic: a second hand slightly larger than the first.</summary>
public sealed class SeijaCrackedMirror() : SeijaRelic(RelicRarity.Starter)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && player.PlayerCombatState?.TurnNumber == 2)
        {
            Flash();
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }
}

/// <summary>What Touch of Orobas makes of <see cref="SeijaCrackedMirror"/>.</summary>
public sealed class SeijaFlawlessMirror() : SeijaRelic(RelicRarity.Starter)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && player.PlayerCombatState?.TurnNumber >= 2)
        {
            Flash();
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }
}

public sealed class SeijaUpsideDownSandals() : SeijaRelic(RelicRarity.Common, Term.TwoFaced)
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && player.PlayerCombatState?.TurnNumber == 1)
        {
            Flash();
            await Sense.Set(choiceContext, Owner, reversed: true);
        }
    }
}

public sealed class SeijaMalletReplica() : SeijaRelic(RelicRarity.Uncommon, Term.Flip)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Unpowered)];

    public override async Task OnFlipped(PlayerChoiceContext context, int flips)
    {
        if (flips == 1)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
        }
    }
}

/// <summary>Counts flips across turns and combats.</summary>
public sealed class SeijaWantedPoster() : SeijaRelic(RelicRarity.Rare, Term.Flip)
{
    private int _flips;

    public override bool ShowCounter => true;

    public override int DisplayAmount => _flips;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Flips", 6), new EnergyVar(1)];

    [SavedProperty]
    public int SeijaFlips
    {
        get => _flips;
        set
        {
            AssertMutable();
            _flips = value;
            InvokeDisplayAmountChanged();
        }
    }

    public override async Task OnFlipped(PlayerChoiceContext context, int flips)
    {
        SeijaFlips = (_flips + 1) % DynamicVars["Flips"].IntValue;
        if (_flips == 0)
        {
            Flash();
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        }
    }
}
