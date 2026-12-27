namespace Momiji.Cards;

/// <summary>Base des cartes de Momiji : bulles d'aide, illustration de remplacement et raccourcis d'effets.</summary>
[Pool(typeof(MomijiCardPool))]
public abstract class MomijiCard(int cost, CardType type, CardRarity rarity, TargetType target, Tip tips = Tip.None)
    : CustomCardModel(cost, type, rarity, target)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Tips.For(tips);

    public override string CustomPortraitPath => Art.Card(this);

    /// <summary>Coût tant que cette carte est Repérée, lu par <see cref="Core.MomijiDirector"/>. Par défaut, inchangé.</summary>
    public virtual decimal SpottedCost(decimal cost) => cost;

    protected bool IsSpotted => ScoutCmd.IsSpotted(this);

    protected int Value(string name) => DynamicVars[name].IntValue;

    protected static DamageVar Dmg(decimal n) => new(n, ValueProp.Move);
    protected static BlockVar Blk(decimal n) => new(n, ValueProp.Move);
    protected static PowerVar<ScentPower> Scent(decimal n) => new(n);
    protected static PowerVar<RipostePower> Riposte(decimal n) => new(n);
    /// <summary>Nombre de cartes à Guetter.</summary>
    protected static DynamicVar Scout(decimal n) => new("Scout", n);
    /// <summary>Coups qui restent avant la promotion.</summary>
    protected static DynamicVar Promotion(decimal n) => new("Promote", n);
    protected static DynamicVar Advance(decimal n) => new("Advance", n);

    protected void Up(string name, decimal by) => DynamicVars[name].UpgradeValueBy(by);

    protected Task Hit(PlayerChoiceContext ctx, CardPlay play, int hits = 1)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        return DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play).Targeting(play.Target).WithEffect(this, play).Execute(ctx);
    }

    protected Task HitCalculated(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        return DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, play).Targeting(play.Target).WithEffect(this, play).Execute(ctx);
    }

    protected Task HitAll(PlayerChoiceContext ctx, CardPlay play, int hits = 1) =>
        DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play).TargetingAllOpponents(CombatState!).WithEffect(this, play).Execute(ctx);

    protected Task HitRandom(PlayerChoiceContext ctx, CardPlay play, int hits) =>
        DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play).TargetingRandomOpponents(CombatState!).WithEffect(this, play).Execute(ctx);

    protected Task GainBlock(CardPlay play)
    {
        RigAnimations.Guard(this);
        return CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    protected Task Cast()
    {
        RigAnimations.PrepareCast(this);
        return CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
    }

    protected Task<IReadOnlyList<CardModel>> DoScout(PlayerChoiceContext ctx) => ScoutCmd.Scout(ctx, Owner, Value("Scout"));

    protected Task Draw(PlayerChoiceContext ctx) => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);

    /// <summary>Gagne de la Riposte.</summary>
    protected Task Guard(PlayerChoiceContext ctx) => ApplyTo<RipostePower>(ctx, Owner.Creature);

    /// <summary>Applique un pouvoir à la cible, avec le montant de la variable du même nom.</summary>
    protected async Task ApplyTo<T>(PlayerChoiceContext ctx, Creature? target) where T : PowerModel
    {
        if (target is { IsAlive: true })
        {
            await PowerCmd.Apply<T>(ctx, target, DynamicVars[typeof(T).Name].BaseValue, Owner.Creature, this);
        }
    }

    protected async Task ApplyToAll<T>(PlayerChoiceContext ctx) where T : PowerModel =>
        await PowerCmd.Apply<T>(ctx, CombatState!.HittableEnemies.ToList(), DynamicVars[typeof(T).Name].BaseValue, Owner.Creature, this);

    protected static int OtherSpotted(CardModel card) => card.IsMutable && card.Owner != null ? ScoutCmd.SpottedInHand(card.Owner, card) : 0;
}

/// <summary>Carte Pouvoir : applique <typeparamref name="T"/> à Momiji, avec un montant et une amélioration.</summary>
public abstract class MomijiPowerCard<T>(int cost, CardRarity rarity, decimal amount, decimal upgrade = 0m, bool cheaper = false, Tip tips = Tip.None)
    : MomijiCard(cost, CardType.Power, rarity, TargetType.Self, tips) where T : PowerModel
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<T>("Amount", amount)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Cast();
        await PowerCmd.Apply<T>(choiceContext, Owner.Creature, DynamicVars["Amount"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        if (upgrade != 0m)
        {
            Up("Amount", upgrade);
        }
        if (cheaper)
        {
            EnergyCost.UpgradeBy(-1);
        }
    }
}

/// <summary>Pièce de shogi : après « Promote » coups joués, devient <see cref="PromotedForm"/> pour le reste du combat.</summary>
public abstract class PieceCard(int cost, CardType type, CardRarity rarity, TargetType target, Tip tips = Tip.None)
    : MomijiCard(cost, type, rarity, target, tips | Tip.Promote)
{
    private int _discount;

    public abstract CardModel PromotedForm { get; }

    protected override IEnumerable<IHoverTip> ExtraHoverTips => base.ExtraHoverTips.Append(HoverTipFactory.FromCard(PromotedForm, IsUpgraded));

    /// <summary>Retire des coups au décompte. Vrai quand la Pièce doit être promue.</summary>
    public bool CountDown(int count)
    {
        DynamicVar left = DynamicVars["Promote"];
        left.BaseValue = Math.Max(0m, left.BaseValue - count);
        return left.BaseValue == 0m;
    }

    /// <summary>Applique la réduction totale du joueur, sans jamais descendre sous 1 coup.</summary>
    public void ApplyDiscount(int total)
    {
        if (total != _discount)
        {
            DynamicVar left = DynamicVars["Promote"];
            left.BaseValue = Math.Max(1m, left.BaseValue - (total - _discount));
            _discount = total;
        }
    }

    public void QueuePromotion(CardModel form) => TransformIntoAfterPlay = form;
}

/// <summary>Forme promue d'une Pièce : jeton, jamais proposé en récompense.</summary>
[Pool(typeof(MegaCrit.Sts2.Core.Models.CardPools.TokenCardPool))]
public abstract class PromotedCard(int cost, CardType type, TargetType target, Tip tips = Tip.None)
    : MomijiCard(cost, type, CardRarity.Token, target, tips);
