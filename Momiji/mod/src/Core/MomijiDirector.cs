using Momiji.Cards;

namespace Momiji.Core;

/// <summary>Règles de Momiji actives dans tous les combats : cartes Repérées et décompte des Pièces.</summary>
public sealed class MomijiDirector : CustomSingletonModel
{
    public MomijiDirector() : base(HookType.Combat)
    {
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay) => CardEffects.BeforePlay(cardPlay);

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        PromotionCmd.ApplyDiscounts(player);
        return Task.CompletedTask;
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        if (card is PieceCard)
        {
            PromotionCmd.ApplyDiscounts(card.Owner);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (!ScoutCmd.IsSpotted(card))
        {
            return;
        }
        await MomijiEvents.Raise(card.Owner.Creature.CombatState, l => l.AfterSpottedDrawn(choiceContext, card));
    }

    /// <summary>Réduction des cartes Repérées : valable tant que la carte l'est, d'où qu'elle soit arrivée en main.</summary>
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card is MomijiCard own && ScoutCmd.IsSpotted(card) ? own.SpottedCost(originalCost) : originalCost;
        return modifiedCost != originalCost;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is PieceCard piece)
        {
            await PromotionCmd.AfterPlayed(choiceContext, piece, cardPlay);
        }
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card.Pile?.Type is not (PileType.Draw or PileType.Hand or PileType.Play) && ScoutCmd.IsSpotted(card))
        {
            card.RemoveKeyword(MomijiKeywords.Spotted);
            card.InvokeEnergyCostChanged();
        }
        return Task.CompletedTask;
    }
}
