namespace Momiji.Powers;

public abstract class MomijiPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>Icône du jeu utilisée tant qu'aucune image n'est fournie.</summary>
    protected abstract string VanillaIcon { get; }

    protected virtual Tip Tips => Tip.None;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Core.Tips.For(Tips);

    public override string CustomPackedIconPath => Art.Power(this, VanillaIcon);

    public override string CustomBigIconPath => Art.BigPower(this, VanillaIcon);
}

/// <summary>Flair : le premier coup de chaque Attaque fait +X dégâts à cet ennemi, puis le Flair baisse de 1.</summary>
public sealed class ScentPower : MomijiPower
{
    private bool _struck;

    public override PowerType Type => PowerType.Debuff;
    protected override string VanillaIcon => "vulnerable_power";

    public override Task BeforeAttack(AttackCommand command)
    {
        _struck = false;
        return Task.CompletedTask;
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        _struck = false;
        return Task.CompletedTask;
    }

    /// <summary>Bonus fixe ajouté après tous les multiplicateurs : ni Faiblesse ni autre debuff de l'attaquant ne le réduit.
    /// Le jeu n'a pas de crochet additif tardif : on rend le facteur qui ajoute exactement le Flair, avec une marge infime
    /// pour que l'arrondi vers le bas ne perde jamais un point.</summary>
    public override decimal ModifyDamageMultiplicativeLate(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        !_struck && amount > 0m && IsTracked(target, props, dealer, cardSource) ? (amount + Amount) / amount + 1e-20m : 1m;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_struck || !IsTracked(target, props, dealer, cardSource))
        {
            return;
        }
        _struck = true;
        Flash();
        if (cardSource is not IKeepsScent && !dealer!.HasPower<WhiteWolfFormPower>())
        {
            await PowerCmd.Decrement(this);
        }
    }

    private bool IsTracked(Creature? target, ValueProp props, Creature? dealer, CardModel? cardSource) =>
        target == Owner && dealer?.Player != null && cardSource?.Type == CardType.Attack && props.IsPoweredAttack();
}

/// <summary>Riposte : un coup ennemi bloqué, même en partie, est rendu. Disparaît au début du tour suivant.</summary>
public sealed class RipostePower : MomijiPower
{
    protected override string VanillaIcon => "thorns_power";

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer == null || dealer.Side == Owner.Side || !props.IsPoweredAttack() || result.BlockedDamage <= 0)
        {
            return;
        }
        List<Creature> targets = [dealer];
        Creature defender = Owner;
        ICombatState combat = CombatState;
        Flash();
        MapleVfx.Start(defender, targets, fx => fx.Riposte());
        await CreatureCmd.Damage(choiceContext, targets, Amount, ValueProp.Unpowered, defender);
        await MomijiEvents.Raise(combat, l => l.AfterRiposte(choiceContext, defender));
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner) && !Owner.HasPower<ImmovableGuardPower>())
        {
            await PowerCmd.Remove(this);
        }
    }
}
