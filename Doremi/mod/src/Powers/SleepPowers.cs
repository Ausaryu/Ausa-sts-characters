
namespace Doremi.Powers;

public abstract class DoremiPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>Icône du jeu utilisée tant qu'aucune image n'est fournie.</summary>
    protected abstract string VanillaIcon { get; }

    protected virtual Tip Tips => Tip.None;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Core.Tips.For(Tips);

    public override string CustomPackedIconPath => Art.Power(this, VanillaIcon);

    public override string CustomBigIconPath => Art.BigPower(this, VanillaIcon);

    protected bool IsPlayerTurn => Owner.CombatState?.CurrentSide == CombatSide.Player;
}

/// <summary>Somnolence : à 10, l'ennemi s'assoupit.</summary>
public sealed class DrowsyPower : DoremiPower
{
    public override PowerType Type => PowerType.Debuff;

    protected override string VanillaIcon => "slow_power";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Threshold", SleepCmd.BaseThreshold)];

    protected override Tip Tips => Tip.Dozing;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        RefreshThreshold();
        return Task.CompletedTask;
    }

    /// <summary>Met à jour le seuil affiché dans la bulle d'aide (Dette de sommeil).</summary>
    public void RefreshThreshold() => DynamicVars["Threshold"].BaseValue = SleepCmd.Threshold(CombatState);

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power == this && amount > 0m)
        {
            await SleepCmd.CheckThreshold(choiceContext, Owner, applier);
        }
    }
}

/// <summary>Assoupi : inflige 50 % de dégâts en moins ; la prochaine Attaque reçue fait le double et réveille (sauf Sommeil de plomb).</summary>
public sealed class DozingPower : DoremiPower
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override string VanillaIcon => "asleep_power";

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        DreamVfx.StartDozing(Owner);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        DreamVfx.StopDozing(oldOwner);
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack())
        {
            return 1m;
        }
        decimal factor = 1m;
        if (dealer == Owner)
        {
            factor *= 0.5m;
        }
        if (target == Owner)
        {
            factor *= 2m;
        }
        return factor;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && dealer != null && props.IsPoweredAttack() && cardSource is not ISilentAttack && !SoundSleepPower.Active(CombatState))
        {
            await SleepCmd.WakeUp(choiceContext, Owner);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
        {
            await SleepCmd.WakeUp(choiceContext, Owner);
        }
    }
}

/// <summary>Terreur nocturne : au réveil, l'ennemi perd autant de PV, puis la Terreur diminue de moitié.</summary>
public sealed class NightTerrorPower : DoremiPower
{
    public override PowerType Type => PowerType.Debuff;

    protected override string VanillaIcon => "nightmare_power";

    protected override Tip Tips => Tip.Dozing;

    public async Task Trigger(PlayerChoiceContext ctx, bool fade)
    {
        Creature owner = Owner;
        ICombatState? combat = owner.CombatState;
        if (combat == null || owner.IsDead)
        {
            return;
        }
        decimal damage = Amount;
        if (combat.Players.Any(p => p.Relics.Any(r => r is Relics.NightmareLantern)))
        {
            damage = Math.Floor(damage * 1.5m);
        }
        Flash();
        await DreamVfx.Terror(owner);
        await CreatureCmd.Damage(ctx, owner, damage, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        bool keeps = combat.Players.Any(p => p.Creature.HasPower<PavorPower>());
        if (fade && owner.IsAlive && !keeps)
        {
            await PowerCmd.ModifyAmount(ctx, this, -(Amount - Amount / 2), null, null);
        }
    }
}

/// <summary>Affiche le Songe sur Doremy : nombre de cartes et, au survol, les prochaines à se réveiller. Garde aussi l'historique des réveils.</summary>
public sealed class DreamscapePower : DoremiPower
{
    private const int PreviewedCards = 4;

    private HashSet<CardModel>? _awakenedThisTurn;

    protected override string VanillaIcon => "slumber_power";

    /// <summary>Nombre de cartes réveillées depuis le début du combat.</summary>
    public int AwakenedThisCombat { get; private set; }

    public override int DisplayAmount => IsMutable && Owner?.Player != null ? DreamCmd.Count(Owner.Player) : 0;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        IsMutable && Owner?.Player != null
            ? DreamCmd.Cards(Owner.Player).Take(PreviewedCards).Select(c => HoverTipFactory.FromCard(c)).ToList()
            : [];

    public static int AwakenedCount(CardModel card) =>
        card.IsMutable && card.Owner?.Creature.GetPower<DreamscapePower>() is { } power ? power.AwakenedThisCombat : 0;

    public bool WokeThisTurn(CardModel card) => _awakenedThisTurn?.Contains(card) ?? false;

    public void StartTurn() => _awakenedThisTurn = null;

    public void NoteAwakened(CardModel card)
    {
        AssertMutable();
        AwakenedThisCombat++;
        (_awakenedThisTurn ??= []).Add(card);
        Refresh();
    }

    public void Refresh() => InvokeDisplayAmountChanged();
}
