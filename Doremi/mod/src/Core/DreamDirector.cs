namespace Doremi.Core;

/// <summary>Règle du Songe, active dans tous les combats : au début du tour, la carte la plus ancienne se réveille.</summary>
public sealed class DreamDirector : CustomSingletonModel
{
    public DreamDirector() : base(HookType.Combat)
    {
    }

    // Les abonnés des mods passent après les reliques : le Bonnet de nuit a déjà rempli le Songe au premier tour.
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        player.Creature.GetPower<DreamscapePower>()?.StartTurn();
        if (DreamCmd.Count(player) == 0)
        {
            return;
        }
        int extra = combatState.IterateHookListeners().OfType<IExtraAwaken>().ToList().Sum(e => e.ExtraAwaken(player));
        await DreamCmd.AwakenNext(choiceContext, player, 1 + extra);
    }

    /// <summary>Pose et effet visuel de la carte ; l'effet d'une attaque part plus tard, après le geste de Doremy.</summary>
    public override Task BeforeCardPlayed(CardPlay cardPlay) => CardEffects.BeforePlay(cardPlay);

    public override Task AfterCombatVictory(MegaCrit.Sts2.Core.Rooms.CombatRoom room)
    {
        foreach (Player player in room.CombatState.Players.Where(p => p.Character is DoremySweet && p.Creature.IsAlive))
        {
            DreamVfx.Victory(player.Creature);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        bool entered = card.Pile?.Type == DreamPile.Dream;
        if (!entered && oldPileType != DreamPile.Dream)
        {
            return;
        }
        Creature creature = card.Owner.Creature;
        if (entered && !creature.HasPower<DreamscapePower>())
        {
            await PowerCmd.Apply<DreamscapePower>(new ThrowingPlayerChoiceContext(), creature, 1m, creature, null, silent: true);
        }
        creature.GetPower<DreamscapePower>()?.Refresh();
    }
}
