using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rooms;

namespace Doremi.Relics;

[Pool(typeof(DoremiRelicPool))]
public abstract class DoremiRelic : CustomRelicModel
{
    protected abstract string VanillaIcon { get; }
    protected virtual Tip Tips => Tip.None;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Core.Tips.For(Tips);
    public override string PackedIconPath => Art.Relic(this, VanillaIcon);
    protected override string PackedIconOutlinePath => Art.RelicOutline(this, VanillaIcon);
    protected override string BigIconPath => Art.BigRelic(this, VanillaIcon);

    protected bool IsFirstTurn(Player player) => player == Owner && Owner.PlayerCombatState!.TurnNumber <= 1;
}

/// <summary>Bonnet de nuit (départ) : 2 Moutons dans le Songe au début du combat.</summary>
public class Nightcap : DoremiRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override string VanillaIcon => "big_hat";
    protected override Tip Tips => Tip.Dream | Tip.Sheep;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<RulersNightcap>();

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsFirstTurn(player))
        {
            Flash();
            await DreamCmd.AddSheep(Owner, DynamicVars.Cards.IntValue, DreamPile.Dream);
        }
    }
}

/// <summary>Bonnet de la souveraine : version améliorée du Bonnet de nuit.</summary>
public sealed class RulersNightcap : DoremiRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override string VanillaIcon => "bowler_hat";
    protected override Tip Tips => Tip.Dream | Tip.SheepPlus;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(4)];

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsFirstTurn(player))
        {
            Flash();
            await DreamCmd.AddSheep(Owner, DynamicVars.Cards.IntValue, DreamPile.Dream, upgraded: true);
        }
    }
}

/// <summary>Chaussettes en laine : le premier Mouton joué à chaque tour donne de l'Armure.</summary>
public sealed class WoolSocks : DoremiRelic
{
    private bool _usedThisTurn;

    public override RelicRarity Rarity => RelicRarity.Common;
    protected override string VanillaIcon => "toasty_mittens";
    protected override Tip Tips => Tip.Sheep;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4m, ValueProp.Unpowered)];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is Cards.Sheep && cardPlay.Player == Owner && !_usedThisTurn)
        {
            _usedThisTurn = true;
            Flash();
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null, fast: true);
        }
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner)
        {
            _usedThisTurn = false;
        }
        return Task.CompletedTask;
    }
}

/// <summary>Oreiller de plumes : Somnolence à tous les ennemis au début du combat.</summary>
public sealed class FeatherPillow : DoremiRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override string VanillaIcon => "regal_pillow";
    protected override Tip Tips => Tip.Drowsy;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DrowsyPower>(4m)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsFirstTurn(player))
        {
            Flash();
            await PowerCmd.Apply<DrowsyPower>(choiceContext, Owner.Creature.CombatState!.HittableEnemies.ToList(),
                DynamicVars["DrowsyPower"].BaseValue, Owner.Creature, null);
        }
    }
}

/// <summary>Bocal à rêves : la première carte Dévorée à chaque tour fait piocher.</summary>
public sealed class DreamJar : DoremiRelic, IDreamListener
{
    private bool _usedThisTurn;

    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override string VanillaIcon => "dream_catcher";
    protected override Tip Tips => Tip.Devour;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public async Task AfterDevoured(PlayerChoiceContext ctx, Player player, CardModel card)
    {
        if (player == Owner && !_usedThisTurn)
        {
            _usedThisTurn = true;
            Flash();
            await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner)
        {
            _usedThisTurn = false;
        }
        return Task.CompletedTask;
    }
}

/// <summary>Vieux réveil : un ennemi qui se réveille perd des PV.</summary>
public sealed class OldAlarmClock : DoremiRelic, IDreamListener
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override string VanillaIcon => "pocketwatch";
    protected override Tip Tips => Tip.Dozing;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(5m)];

    public async Task AfterWokeUp(PlayerChoiceContext ctx, Creature enemy)
    {
        if (enemy.IsAlive)
        {
            Flash();
            await CreatureCmd.Damage(ctx, enemy, DynamicVars.HpLoss.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        }
    }
}

/// <summary>Queue de Baku : une carte de plus se réveille au début du tour.</summary>
public sealed class BakuTail : DoremiRelic, IExtraAwaken
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override string VanillaIcon => "fur_coat";
    protected override Tip Tips => Tip.Dream;
    public int ExtraAwaken(Player player) => player == Owner ? 1 : 0;
}

/// <summary>Lanterne à cauchemars : la Terreur nocturne inflige 50 % de plus. Lu par <see cref="NightTerrorPower.Trigger"/>.</summary>
public sealed class NightmareLantern : DoremiRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override string VanillaIcon => "lantern";
    protected override Tip Tips => Tip.Terror;
}

/// <summary>Élixir outremer : +1 Somnolence appliquée.</summary>
public sealed class UltramarineElixir : DoremiRelic
{
    public override RelicRarity Rarity => RelicRarity.Shop;
    protected override string VanillaIcon => "blood_vial";
    protected override Tip Tips => Tip.Drowsy;

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource) =>
        giver == Owner.Creature && power is DrowsyPower ? 1m : 0m;
}
