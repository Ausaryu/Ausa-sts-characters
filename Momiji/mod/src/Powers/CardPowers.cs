using Momiji.Cards;

namespace Momiji.Powers;

// ---- Peu communs ----

/// <summary>Vigilance : Guetter au début du tour, avant la pioche.</summary>
public sealed class VigilancePower : MomijiPower
{
    protected override string VanillaIcon => "focus_power";
    protected override Tip Tips => Tip.Scout;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            Flash();
            await ScoutCmd.Scout(choiceContext, player, Amount);
        }
    }
}

/// <summary>Piste de sang : Flair à tous les ennemis au début du tour.</summary>
public sealed class BloodTrailPower : MomijiPower
{
    protected override string VanillaIcon => "noxious_fumes_power";
    protected override Tip Tips => Tip.Scent;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await PowerCmd.Apply<ScentPower>(choiceContext, CombatState.HittableEnemies.ToList(), Amount, Owner, null);
        }
    }
}

/// <summary>Posture de garde : Riposte au début du tour (après la disparition de celle du tour précédent).</summary>
public sealed class GuardStancePower : MomijiPower
{
    protected override string VanillaIcon => "plating_power";
    protected override Tip Tips => Tip.Riposte;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await PowerCmd.Apply<RipostePower>(choiceContext, Owner, Amount, Owner, null);
        }
    }
}

/// <summary>Œil vif : Armure quand une carte Repérée est piochée.</summary>
public sealed class SharpEyesPower : MomijiPower, IMomijiListener
{
    protected override string VanillaIcon => "afterimage_power";
    protected override Tip Tips => Tip.Spotted;

    public async Task AfterSpottedDrawn(PlayerChoiceContext ctx, CardModel card)
    {
        if (card.Owner == Owner.Player)
        {
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
        }
    }
}

/// <summary>Instinct de chasse : les Attaques Repérées font plus de dégâts.</summary>
public sealed class HuntingInstinctPower : MomijiPower
{
    protected override string VanillaIcon => "accuracy_power";
    protected override Tip Tips => Tip.Spotted;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() && cardSource != null && ScoutCmd.IsSpotted(cardSource) ? Amount : 0m;
}

/// <summary>Cheffe de meute : appliquer du Flair donne de l'Armure (une fois par ennemi touché).</summary>
public sealed class PackLeaderPower : MomijiPower
{
    protected override string VanillaIcon => "feel_no_pain_power";
    protected override Tip Tips => Tip.Scent;

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is ScentPower && amount > 0m && applier == Owner)
        {
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
        }
    }
}

/// <summary>Passion du shogi : une promotion fait piocher et donne de l'énergie.</summary>
public sealed class ShogiPassionPower : MomijiPower, IMomijiListener
{
    protected override string VanillaIcon => "dark_embrace_power";
    protected override Tip Tips => Tip.Promote;

    public async Task AfterPromoted(PlayerChoiceContext ctx, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await PlayerCmd.GainEnergy(1m, player);
            await CardPileCmd.Draw(ctx, Amount, player);
        }
    }
}

/// <summary>Égide d’érable : Armure à chaque Riposte.</summary>
public sealed class MapleAegisPower : MomijiPower, IMomijiListener
{
    protected override string VanillaIcon => "barricade_power";
    protected override Tip Tips => Tip.Riposte;

    public async Task AfterRiposte(PlayerChoiceContext ctx, Creature defender)
    {
        if (defender == Owner)
        {
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
        }
    }
}

/// <summary>Marquage du territoire : un ennemi qui attaque prend du Flair.</summary>
public sealed class MarkedTerritoryPower : MomijiPower
{
    protected override string VanillaIcon => "envenom_power";
    protected override Tip Tips => Tip.Scent;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && dealer is { IsAlive: true } && dealer.Side != Owner.Side && props.IsPoweredAttack())
        {
            Flash();
            await PowerCmd.Apply<ScentPower>(choiceContext, dealer, Amount, Owner, null);
        }
    }
}

/// <summary>Relève de la garde (multijoueur) : Armure et Riposte aux autres joueurs au début du tour.</summary>
public sealed class ChangingGuardPower : MomijiPower
{
    protected override string VanillaIcon => "beacon_of_hope_power";
    protected override Tip Tips => Tip.Riposte;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }
        Flash();
        foreach (Creature ally in CombatState.PlayerCreatures.Where(c => c.IsAlive && c != Owner).ToList())
        {
            await CreatureCmd.GainBlock(ally, Amount, ValueProp.Unpowered, null, fast: true);
            await PowerCmd.Apply<RipostePower>(choiceContext, ally, Amount, Owner, null);
        }
    }
}

// ---- Rares ----

/// <summary>Yeux perçants : toute carte piochée est Repérée.</summary>
public sealed class FarseeingEyesPower : MomijiPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string VanillaIcon => "void_form_power";
    protected override Tip Tips => Tip.Spotted;

    // Avant AfterCardDrawn, où se déclenchent les effets des cartes Repérées.
    public override Task AfterCardDrawnEarly(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (card.Owner == Owner.Player)
        {
            ScoutCmd.Spot(card);
        }
        return Task.CompletedTask;
    }
}

/// <summary>Forme du loup blanc : tes Attaques ne réduisent plus le Flair. Lu par <see cref="ScentPower"/>.</summary>
public sealed class WhiteWolfFormPower : MomijiPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string VanillaIcon => "reaper_form_power";
    protected override Tip Tips => Tip.Scent;
}

/// <summary>Garde immuable : la Riposte ne disparaît plus. Lu par <see cref="RipostePower"/>.</summary>
public sealed class ImmovableGuardPower : MomijiPower
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string VanillaIcon => "juggernaut_power";
    protected override Tip Tips => Tip.Riposte;
}

/// <summary>Lame affûtée : +N à chaque gain de Riposte.</summary>
public sealed class HonedBladePower : MomijiPower
{
    protected override string VanillaIcon => "infinite_blades_power";
    protected override Tip Tips => Tip.Riposte;

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource) =>
        giver == Owner && power is RipostePower && amount > 0m ? Amount : 0m;
}

/// <summary>Grand maître : les Pièces, promues ou non, ont Rejouer N.</summary>
public sealed class GrandmasterPower : MomijiPower
{
    protected override string VanillaIcon => "free_power_power";
    protected override Tip Tips => Tip.Promote;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner == Owner.Player && card is PieceCard or PromotedCard ? playCount + Amount : playCount;
}

/// <summary>Odeur du sang : +N à chaque application de Flair.</summary>
public sealed class BloodScentPower : MomijiPower
{
    protected override string VanillaIcon => "rupture_power";
    protected override Tip Tips => Tip.Scent;

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource) =>
        giver == Owner && power is ScentPower && amount > 0m ? Amount : 0m;
}

/// <summary>Château Yagura : jouer une Pièce, promue ou non, donne de l'Armure.</summary>
public sealed class YaguraCastlePower : MomijiPower
{
    protected override string VanillaIcon => "nostalgia_power";
    protected override Tip Tips => Tip.Promote;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is PieceCard or PromotedCard && cardPlay.Player == Owner.Player)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
        }
    }
}

/// <summary>Prédatrice : la première fois que tu appliques du Flair à chaque tour, gagne de la Force.</summary>
public sealed class ApexPredatorPower : MomijiPower
{
    private bool _usedThisTurn;

    protected override string VanillaIcon => "demon_form_power";
    protected override Tip Tips => Tip.Scent;

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (!_usedThisTurn && power is ScentPower && amount > 0m && applier == Owner)
        {
            _usedThisTurn = true;
            Flash();
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
        }
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            _usedThisTurn = false;
        }
        return Task.CompletedTask;
    }
}

/// <summary>Pas redoublé : les premières cartes Repérées de chaque tour sont jouées une fois de plus.</summary>
public sealed class EchoingStepPower : MomijiPower
{
    private int _usedThisTurn;

    protected override string VanillaIcon => "echo_form_power";
    protected override Tip Tips => Tip.Spotted;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner.Creature == Owner && _usedThisTurn < Amount && ScoutCmd.IsSpotted(card) ? playCount + 1 : playCount;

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

/// <summary>Représailles : à la fin de ton tour, inflige ta Riposte à tous les ennemis.</summary>
public sealed class RetaliationPower : MomijiPower
{
    protected override string VanillaIcon => "countdown_power";
    protected override Tip Tips => Tip.Riposte;

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        int riposte = Owner.GetPowerAmount<RipostePower>();
        if (participants.Contains(Owner) && riposte > 0 && CombatState.HittableEnemies.Any())
        {
            Flash();
            List<Creature> targets = CombatState.HittableEnemies.ToList();
            MapleVfx.Start(Owner, targets, fx => fx.Riposte());
            await CreatureCmd.Damage(choiceContext, targets, riposte * Amount, ValueProp.Unpowered, Owner);
        }
    }
}

/// <summary>Feuilles mortes : chaque carte défaussée en Guettant blesse un ennemi aléatoire.</summary>
public sealed class FallingLeavesPower : MomijiPower, IMomijiListener
{
    protected override string VanillaIcon => "slumber_power";
    protected override Tip Tips => Tip.Scout;

    public async Task AfterScouted(PlayerChoiceContext ctx, Player player, IReadOnlyList<CardModel> kept, IReadOnlyList<CardModel> discarded)
    {
        if (player != Owner.Player)
        {
            return;
        }
        for (int i = 0; i < discarded.Count; i++)
        {
            Creature? enemy = player.RunState.Rng.CombatTargets.NextItem(CombatState.HittableEnemies);
            if (enemy == null || CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }
            Flash();
            await CreatureCmd.Damage(ctx, enemy, Amount, ValueProp.Unpowered, Owner);
        }
    }
}

// ---- Ancienne ----

/// <summary>Le Col : Guet, Riposte et Flair à chaque tour.</summary>
public sealed class MountainPassPower : MomijiPower
{
    protected override string VanillaIcon => "retain_hand_power";
    protected override Tip Tips => Tip.Scout | Tip.Riposte | Tip.Scent;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            await ScoutCmd.Scout(choiceContext, player, Amount);
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            Flash();
            await PowerCmd.Apply<RipostePower>(choiceContext, Owner, Amount, Owner, null);
            await PowerCmd.Apply<ScentPower>(choiceContext, CombatState.HittableEnemies.ToList(), Amount, Owner, null);
        }
    }
}

/// <summary>Lire le plateau : les N prochaines Attaques ou Compétences jouées ce tour sont jouées une fois de plus.</summary>
public sealed class ReadTheBoardPower : MomijiPower
{
    protected override string VanillaIcon => "duplication_power";

    private bool Doubles(CardModel card) => card.Owner.Creature == Owner && card.Type is CardType.Attack or CardType.Skill;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        Doubles(card) ? playCount + 1 : playCount;

    public override async Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (Doubles(card))
        {
            await PowerCmd.Decrement(this);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
