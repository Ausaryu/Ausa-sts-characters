using Doremi.Cards;
using MegaCrit.Sts2.Core.Entities.Players;

namespace Doremi.Powers;

// ---- Peu communs ----

/// <summary>Appétit du Baku : Dévorer donne de l'Armure.</summary>
public sealed class BakuAppetitePower : DoremiPower, IDreamListener
{
    protected override string VanillaIcon => "feel_no_pain_power";
    protected override Tip Tips => Tip.Devour;

    public async Task AfterDevoured(PlayerChoiceContext ctx, Player player, CardModel card)
    {
        if (player == Owner.Player)
        {
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
        }
    }
}

/// <summary>Carburant à cauchemars : Dévorer applique de la Terreur nocturne à un ennemi aléatoire.</summary>
public sealed class NightmareFuelPower : DoremiPower, IDreamListener
{
    protected override string VanillaIcon => "dark_embrace_power";
    protected override Tip Tips => Tip.Devour | Tip.Terror;

    public async Task AfterDevoured(PlayerChoiceContext ctx, Player player, CardModel card)
    {
        if (player != Owner.Player)
        {
            return;
        }
        Creature? enemy = player.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
        if (enemy != null)
        {
            await PowerCmd.Apply<NightTerrorPower>(ctx, enemy, Amount, Owner, null);
        }
    }
}

/// <summary>Chien de berger : ajoute des Moutons à la main au début du tour.</summary>
public sealed class SheepDogPower : DoremiPower
{
    protected override string VanillaIcon => "infinite_blades_power";
    protected override Tip Tips => Tip.Sheep;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            Flash();
            await DreamCmd.AddSheep(player, Amount, PileType.Hand);
        }
    }
}

/// <summary>Doux sommeil : Somnolence à tous les ennemis au début du tour.</summary>
public sealed class SweetSlumberPower : DoremiPower
{
    protected override string VanillaIcon => "noxious_fumes_power";
    protected override Tip Tips => Tip.Drowsy;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await PowerCmd.Apply<DrowsyPower>(choiceContext, CombatState.HittableEnemies.ToList(), Amount, Owner, null);
        }
    }
}

/// <summary>Laine épaisse : les Moutons joués donnent plus d'Armure et 1 Somnolence de plus.</summary>
public sealed class FluffyWoolPower : DoremiPower
{
    protected override string VanillaIcon => "accuracy_power";
    protected override Tip Tips => Tip.Sheep;

    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && cardSource is Sheep ? Amount : 0m;

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource) =>
        giver == Owner && power is DrowsyPower && cardSource is Sheep ? 1m : 0m;
}

/// <summary>Sommeil léger : pioche quand un ennemi se réveille (au tour suivant s'il se réveille seul).</summary>
public sealed class LightSleeperPower : DoremiPower, IDreamListener
{
    protected override string VanillaIcon => "draw_cards_next_turn_power";
    protected override Tip Tips => Tip.Dozing;

    public async Task AfterWokeUp(PlayerChoiceContext ctx, Creature enemy)
    {
        Flash();
        if (IsPlayerTurn)
        {
            await CardPileCmd.Draw(ctx, Amount, Owner.Player!);
        }
        else
        {
            await PowerCmd.Apply<DrawCardsNextTurnPower>(ctx, Owner, Amount, Owner, null);
        }
    }
}

/// <summary>Tisse-rêves : les cartes Dévorées vont dans la défausse au lieu d'être Épuisées (lu par <see cref="DreamCmd"/>).</summary>
public sealed class DreamweaverPower : DoremiPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string VanillaIcon => "plating_power";
    protected override Tip Tips => Tip.Devour;
}

/// <summary>Effroi rampant : appliquer de la Somnolence applique aussi de la Terreur nocturne.</summary>
public sealed class CreepingDreadPower : DoremiPower
{
    protected override string VanillaIcon => "envenom_power";
    protected override Tip Tips => Tip.Drowsy | Tip.Terror;

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is DrowsyPower && amount > 0m && applier == Owner && power.Owner is { IsAlive: true } enemy)
        {
            await PowerCmd.Apply<NightTerrorPower>(choiceContext, enemy, Amount, Owner, null);
        }
    }
}

/// <summary>Paupières lourdes : la Somnolence appliquée augmente.</summary>
public sealed class HeavyEyelidsPower : DoremiPower
{
    protected override string VanillaIcon => "focus_power";
    protected override Tip Tips => Tip.Drowsy;

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource) =>
        giver == Owner && power is DrowsyPower ? Amount : 0m;
}

/// <summary>Beaux rêves : Armure quand un ennemi s'assoupit.</summary>
public sealed class PleasantDreamsPower : DoremiPower, IDreamListener
{
    protected override string VanillaIcon => "afterimage_power";
    protected override Tip Tips => Tip.Dozing;

    public async Task AfterDozedOff(PlayerChoiceContext ctx, Creature enemy)
    {
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>Inconscient collectif (multijoueur) : Armure à tous les joueurs quand un ennemi s'assoupit.</summary>
public sealed class CollectiveUnconsciousPower : DoremiPower, IDreamListener
{
    protected override string VanillaIcon => "beacon_of_hope_power";
    protected override Tip Tips => Tip.Dozing;

    public async Task AfterDozedOff(PlayerChoiceContext ctx, Creature enemy)
    {
        Flash();
        foreach (Creature ally in CombatState.PlayerCreatures.Where(c => c.IsAlive).ToList())
        {
            await CreatureCmd.GainBlock(ally, Amount, ValueProp.Unpowered, null, fast: true);
        }
    }
}

// ---- Rares ----

/// <summary>Forme du songe : cartes supplémentaires réveillées au début du tour.</summary>
public sealed class DreamFormPower : DoremiPower, IExtraAwaken
{
    protected override string VanillaIcon => "void_form_power";
    protected override Tip Tips => Tip.Dream;

    public int ExtraAwaken(Player player) => player == Owner.Player ? Amount : 0;
}

/// <summary>Rêve lucide : les cartes qui se réveillent coûtent 0. Lu par <see cref="DreamCmd.Awaken"/>.</summary>
public sealed class LucidDreamPower : DoremiPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string VanillaIcon => "free_power_power";
    protected override Tip Tips => Tip.Dream;
}

/// <summary>Pavor nocturnus : la Terreur nocturne ne diminue plus. Lu par <see cref="NightTerrorPower.Trigger"/>.</summary>
public sealed class PavorPower : DoremiPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string VanillaIcon => "reaper_form_power";
    protected override Tip Tips => Tip.Terror;
}

/// <summary>Sommeil de plomb : les Attaques ne réveillent plus les ennemis Assoupis, qui dorment jusqu'à la fin de leur tour.
/// Lu par <see cref="DozingPower.AfterDamageReceived"/>.</summary>
public sealed class SoundSleepPower : DoremiPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string VanillaIcon => "asleep_power";
    protected override Tip Tips => Tip.Dozing;

    public static bool Active(ICombatState? combat) => combat != null && combat.Players.Any(p => p.Creature.HasPower<SoundSleepPower>());
}

/// <summary>Dette de sommeil : seuil de Somnolence abaissé. Lu par <see cref="SleepCmd.Threshold"/>.</summary>
public sealed class SleepDebtPower : DoremiPower
{
    protected override string VanillaIcon => "countdown_power";
    protected override Tip Tips => Tip.Drowsy;

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this)
        {
            return;
        }
        foreach (Creature enemy in CombatState.HittableEnemies.ToList())
        {
            enemy.GetPower<DrowsyPower>()?.RefreshThreshold();
            await SleepCmd.CheckThreshold(choiceContext, enemy, Owner);
        }
    }
}

/// <summary>Toison d'or : jouer ou Dévorer un Mouton blesse tous les ennemis, sans les réveiller.</summary>
public sealed class GoldenFleecePower : DoremiPower, IDreamListener
{
    public async Task AfterDevoured(PlayerChoiceContext ctx, Player player, CardModel card)
    {
        if (card is Sheep && player == Owner.Player)
        {
            Flash();
            await CreatureCmd.Damage(ctx, CombatState.HittableEnemies.ToList(), Amount, ValueProp.Unpowered, Owner);
        }
    }

    protected override string VanillaIcon => "juggernaut_power";
    protected override Tip Tips => Tip.Sheep;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is Sheep && cardPlay.Player == Owner.Player)
        {
            Flash();
            await CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies.ToList(), Amount, ValueProp.Unpowered, Owner);
        }
    }
}

/// <summary>Baku insatiable : Dévorer donne de la Force.</summary>
public sealed class InsatiableBakuPower : DoremiPower, IDreamListener
{
    protected override string VanillaIcon => "rupture_power";
    protected override Tip Tips => Tip.Devour;

    public async Task AfterDevoured(PlayerChoiceContext ctx, Player player, CardModel card)
    {
        if (player == Owner.Player)
        {
            await PowerCmd.Apply<StrengthPower>(ctx, Owner, Amount, Owner, null);
        }
    }
}

/// <summary>Grande rêveuse : Armure en fin de tour pour chaque carte dans le Songe.</summary>
public sealed class DeepDreamerPower : DoremiPower
{
    protected override string VanillaIcon => "barricade_power";
    protected override Tip Tips => Tip.Dream;

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        int count = DreamCmd.Count(Owner.Player);
        if (participants.Contains(Owner) && count > 0)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, Amount * count, ValueProp.Unpowered, null);
        }
    }
}

/// <summary>Double onirique : les premières cartes réveillées jouées chaque tour sont jouées une fois de plus.</summary>
public sealed class DreamSelfPower : DoremiPower
{
    private int _usedThisTurn;

    protected override string VanillaIcon => "echo_form_power";
    protected override Tip Tips => Tip.Dream;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        bool applies = card.Owner.Creature == Owner && _usedThisTurn < Amount
            && (Owner.GetPower<DreamscapePower>()?.WokeThisTurn(card) ?? false);
        return applies ? playCount + 1 : playCount;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        _usedThisTurn++;
        Flash();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            _usedThisTurn = 0;
        }
        return Task.CompletedTask;
    }
}

/// <summary>Rêverie : en fin de tour, Rêver jusqu'à N cartes.</summary>
public sealed class ReveriePower : DoremiPower
{
    protected override string VanillaIcon => "retain_hand_power";
    protected override Tip Tips => Tip.Dream;

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player && PileType.Hand.GetPile(player).Cards.Count > 0)
        {
            await DreamCmd.FromHand(choiceContext, player, Amount, this, upTo: true);
        }
    }
}

/// <summary>Nuits hantées : Terreur nocturne à tous les ennemis au début du tour.</summary>
public sealed class HauntedNightsPower : DoremiPower
{
    protected override string VanillaIcon => "demon_form_power";
    protected override Tip Tips => Tip.Terror;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await PowerCmd.Apply<NightTerrorPower>(choiceContext, CombatState.HittableEnemies.ToList(), Amount, Owner, null);
        }
    }
}

// ---- Ancienne ----

/// <summary>Monde des rêves : les cartes jouées vont dans le Songe au lieu de la défausse, et le Songe s'écoule plus vite.
/// Une carte réveillée ce tour va normalement en défausse : sinon deux cartes qui se réveillent l'une l'autre bouclent sans fin.</summary>
public sealed class DreamWorldPower : DoremiPower, IExtraAwaken
{
    protected override string VanillaIcon => "nostalgia_power";
    protected override Tip Tips => Tip.Dream;

    public int ExtraAwaken(Player player) => player == Owner.Player ? Amount : 0;

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation) =>
        card.Owner == Owner.Player && cardLocation.pileType == PileType.Discard
        && !(Owner.GetPower<DreamscapePower>()?.WokeThisTurn(card) ?? false)
            ? new CardLocation(cardLocation.player, DreamPile.Dream, CardPilePosition.Bottom)
            : cardLocation;
}
