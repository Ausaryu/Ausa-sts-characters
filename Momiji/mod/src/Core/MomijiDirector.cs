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
        if (card is MomijiCard own)
        {
            await own.OnSpottedDrawn(choiceContext);
        }
        await MomijiEvents.Raise(card.Owner.Creature.CombatState, l => l.AfterSpottedDrawn(choiceContext, card));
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
        }
        return Task.CompletedTask;
    }
}
