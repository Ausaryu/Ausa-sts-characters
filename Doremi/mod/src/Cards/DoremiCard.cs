namespace Doremi.Cards;

/// <summary>Base des cartes de Doremy : bulles d'aide, illustration de remplacement et raccourcis d'effets.</summary>
[Pool(typeof(DoremiCardPool))]
public abstract class DoremiCard(int cost, CardType type, CardRarity rarity, TargetType target, Tip tips = Tip.None)
    : CustomCardModel(cost, type, rarity, target)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Tips.For(tips);

    public override string CustomPortraitPath => Art.Card(this);

    /// <summary>Effet « Réveil » : appelé quand cette carte quitte le Songe en se réveillant.</summary>
    public virtual Task OnAwaken(PlayerChoiceContext ctx) => Task.CompletedTask;

    /// <summary>Appelé quand cette carte est Dévorée.</summary>
    public virtual Task OnDevoured(PlayerChoiceContext ctx) => Task.CompletedTask;

    protected int Value(string name) => DynamicVars[name].IntValue;

    protected static DamageVar Dmg(decimal n) => new(n, ValueProp.Move);
    protected static BlockVar Blk(decimal n) => new(n, ValueProp.Move);
    protected static PowerVar<DrowsyPower> Drowsy(decimal n) => new(n);
    protected static PowerVar<NightTerrorPower> Terror(decimal n) => new(n);
    /// <summary>Nombre de cartes à Rêver.</summary>
    protected static DynamicVar Dream(decimal n) => new("Dream", n);
    /// <summary>Nombre maximal de cartes à Dévorer.</summary>
    protected static DynamicVar Devour(decimal n) => new("Devour", n);
    protected static DynamicVar SheepCount(decimal n) => new("Sheep", n);

    protected void Up(string name, decimal by) => DynamicVars[name].UpgradeValueBy(by);

    protected Task Hit(PlayerChoiceContext ctx, CardPlay play, int hits = 1)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        return DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play).WithEffect(this, play).Targeting(play.Target).Execute(ctx);
    }

    protected Task HitCalculated(PlayerChoiceContext ctx, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        return DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, play).WithEffect(this, play).Targeting(play.Target).Execute(ctx);
    }

    protected Task HitAll(PlayerChoiceContext ctx, CardPlay play, int hits = 1) =>
        DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play).WithEffect(this, play).TargetingAllOpponents(CombatState!).Execute(ctx);

    protected Task HitAllCalculated(PlayerChoiceContext ctx, CardPlay play) =>
        DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, play).WithEffect(this, play).TargetingAllOpponents(CombatState!).Execute(ctx);

    protected Task HitRandom(PlayerChoiceContext ctx, CardPlay play, int hits) =>
        DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play).WithRandomEffect(this).TargetingRandomOpponents(CombatState!).Execute(ctx);

    protected Task GainBlock(CardPlay play) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);

    /// <summary>Son d'incantation et courte attente. La pose et l'effet visuel sont déjà partis (CardEffects.BeforePlay).</summary>
    protected Task Cast()
    {
        SfxCmd.Play(Owner.Character.CastSfx);
        return Cmd.CustomScaledWait(Owner.Character.CastAnimDelay * .5f, Owner.Character.CastAnimDelay);
    }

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

    protected async Task<bool> DevourUpTo(PlayerChoiceContext ctx) => (await DreamCmd.Devour(ctx, Owner, Value("Devour"))).Count > 0;

    protected Task DreamFromHand(PlayerChoiceContext ctx) => DreamCmd.FromHand(ctx, Owner, Value("Dream"), this);

    /// <summary>À renvoyer depuis GetResultLocationForCardPlay : la carte jouée va dans le Songe au lieu de la défausse.</summary>
    protected static CardLocation IntoDream(CardLocation normal) =>
        normal.pileType == PileType.Discard ? new CardLocation(normal.player, DreamPile.Dream, CardPilePosition.Bottom) : normal;

    protected static int DreamCount(CardModel card) => card.IsMutable ? DreamCmd.Count(card.Owner) : 0;
    protected static int DreamSheep(CardModel card) => card.IsMutable ? DreamCmd.CountSheep(card.Owner) : 0;
}

/// <summary>Carte Pouvoir : applique <typeparamref name="T"/> à Doremy, avec un montant et une amélioration.</summary>
public abstract class DoremiPowerCard<T>(int cost, CardRarity rarity, decimal amount, decimal upgrade = 0m, bool cheaper = false, Tip tips = Tip.None)
    : DoremiCard(cost, CardType.Power, rarity, TargetType.Self, tips) where T : PowerModel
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
