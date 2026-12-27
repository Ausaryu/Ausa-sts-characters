using MegaCrit.Sts2.Core.Entities.Relics;
using Momiji.Cards;

namespace Momiji.Relics;

[Pool(typeof(MomijiRelicPool))]
public abstract class MomijiRelic : CustomRelicModel
{
    protected abstract string VanillaIcon { get; }
    protected virtual Tip Tips => Tip.None;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Core.Tips.For(Tips);
    public override string PackedIconPath => Art.Relic(this, VanillaIcon);
    protected override string PackedIconOutlinePath => Art.RelicOutline(this, VanillaIcon);
    protected override string BigIconPath => Art.BigRelic(this, VanillaIcon);

    protected bool IsTurn(Player player, int last) => player == Owner && Owner.PlayerCombatState!.TurnNumber <= last;
}

/// <summary>Cloche de guet (départ) : Guetter 4 au début du combat.</summary>
public sealed class WatchBell : MomijiRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override string VanillaIcon => "lantern";
    protected override Tip Tips => Tip.Scout;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(4)];
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<GreatWatchBell>();

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsTurn(player, 1))
        {
            Flash();
            await ScoutCmd.Scout(choiceContext, Owner, DynamicVars.Cards.IntValue);
        }
    }
}

/// <summary>Grande cloche de guet : Guetter 4 pendant les trois premiers tours.</summary>
public sealed class GreatWatchBell : MomijiRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override string VanillaIcon => "pocketwatch";
    protected override Tip Tips => Tip.Scout;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(4), new DynamicVar("Turns", 3m)];

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsTurn(player, DynamicVars["Turns"].IntValue))
        {
            Flash();
            await ScoutCmd.Scout(choiceContext, Owner, DynamicVars.Cards.IntValue);
        }
    }
}

/// <summary>Collier de limier : Flair à tous les ennemis au début du combat.</summary>
public sealed class HoundsCollar : MomijiRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override string VanillaIcon => "blood_vial";
    protected override Tip Tips => Tip.Scent;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ScentPower>(3m)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsTurn(player, 1))
        {
            Flash();
            await PowerCmd.Apply<ScentPower>(choiceContext, Owner.Creature.CombatState!.HittableEnemies.ToList(), DynamicVars["ScentPower"].BaseValue, Owner.Creature, null);
        }
    }
}

/// <summary>Gantelet d'acier : Armure et Riposte au premier tour.</summary>
public sealed class SteelGauntlet : MomijiRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override string VanillaIcon => "toasty_mittens";
    protected override Tip Tips => Tip.Riposte;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4m, ValueProp.Unpowered), new PowerVar<RipostePower>(4m)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsTurn(player, 1))
        {
            Flash();
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null);
            await PowerCmd.Apply<RipostePower>(choiceContext, Owner.Creature, DynamicVars["RipostePower"].BaseValue, Owner.Creature, null);
        }
    }
}

/// <summary>Shogi de voyage : un Pion en main au début du combat.</summary>
public sealed class TravelShogi : MomijiRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override string VanillaIcon => "dream_catcher";
    protected override Tip Tips => Tip.Pawn | Tip.Promote;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsTurn(player, 1))
        {
            Flash();
            await CardPileCmd.AddGeneratedCardToCombat(combatState.CreateCard<Pawn>(Owner), PileType.Hand, Owner);
        }
    }
}

/// <summary>Rondache laquée : la première Riposte entre deux de tes tours donne de l'Armure.</summary>
public sealed class LacqueredBuckler : MomijiRelic, IMomijiListener
{
    private bool _used;

    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override string VanillaIcon => "big_hat";
    protected override Tip Tips => Tip.Riposte;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6m, ValueProp.Unpowered)];

    public async Task AfterRiposte(PlayerChoiceContext ctx, Creature defender)
    {
        if (defender == Owner.Creature && !_used)
        {
            _used = true;
            Flash();
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null, fast: true);
        }
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner)
        {
            _used = false;
        }
        return Task.CompletedTask;
    }
}

/// <summary>Lentille de cristal : le Guet montre 2 cartes de plus.</summary>
public sealed class CrystalLens : MomijiRelic, IScoutBonus
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override string VanillaIcon => "regal_pillow";
    protected override Tip Tips => Tip.Scout;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
    public int ExtraScout(Player player) => player == Owner ? DynamicVars.Cards.IntValue : 0;
}

/// <summary>Traité de grand shogi : au début du combat, une Pièce de la pioche est promue.</summary>
public sealed class ShogiTreatise : MomijiRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override string VanillaIcon => "bowler_hat";
    protected override Tip Tips => Tip.Promote;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (!IsTurn(player, 1))
        {
            return;
        }
        List<PieceCard> pieces = PileType.Draw.GetPile(Owner).Cards.OfType<PieceCard>().ToList();
        if (pieces.Count > 0)
        {
            Flash();
            await PromotionCmd.Promote(choiceContext, Owner.RunState.Rng.CombatTargets.NextItem(pieces)!);
        }
    }
}

/// <summary>Cape du guetteur : la première carte Repérée piochée à chaque tour donne de l'Armure.</summary>
public sealed class LookoutsCloak : MomijiRelic, IMomijiListener
{
    private bool _used;

    public override RelicRarity Rarity => RelicRarity.Shop;
    protected override string VanillaIcon => "fur_coat";
    protected override Tip Tips => Tip.Spotted;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4m, ValueProp.Unpowered)];

    public async Task AfterSpottedDrawn(PlayerChoiceContext ctx, CardModel card)
    {
        if (card.Owner == Owner && !_used)
        {
            _used = true;
            Flash();
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null, fast: true);
        }
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner)
        {
            _used = false;
        }
        return Task.CompletedTask;
    }
}
