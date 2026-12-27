using Momiji.Cards;

namespace Momiji.Core;

/// <summary>Promotion des Pièces de shogi : jouée assez de fois, une Pièce se transforme pour le reste du combat.</summary>
public static class PromotionCmd
{
    /// <summary>Appelé après chaque coup joué avec la Pièce ; le jeu la transforme lui-même une fois le coup terminé.</summary>
    public static async Task AfterPlayed(PlayerChoiceContext ctx, PieceCard piece, CardPlay play)
    {
        if (piece.TransformIntoAfterPlay != null || !piece.CountDown(1) || play.PlayIndex < play.PlayCount - 1)
        {
            return;
        }
        piece.QueuePromotion(CreateForm(piece));
        MapleVfx.Start(piece.Owner.Creature, [], fx => fx.Promote());
        await MomijiEvents.Raise(piece.CombatState, l => l.AfterPromoted(ctx, piece.Owner));
    }

    /// <summary>Avancer N : la Pièce compte N coups de plus, et se transforme sur place si le compte est bon.</summary>
    public static async Task Advance(PlayerChoiceContext ctx, PieceCard piece, int count)
    {
        if (piece.CountDown(count))
        {
            await Promote(ctx, piece);
        }
    }

    /// <summary>Promeut la Pièce sur place. Renvoie la forme promue.</summary>
    public static async Task<CardModel?> Promote(PlayerChoiceContext ctx, PieceCard piece)
    {
        if (CombatManager.Instance.IsOverOrEnding || piece.Pile == null)
        {
            return null;
        }
        Player owner = piece.Owner;
        CardModel form = CreateForm(piece);
        await CardCmd.Transform(piece, form);
        MapleVfx.Start(owner.Creature, [], fx => fx.Promote());
        await MomijiEvents.Raise(owner.Creature.CombatState, l => l.AfterPromoted(ctx, owner));
        return form;
    }

    public static List<PieceCard> PiecesInHand(Player player) => PileType.Hand.GetPile(player).Cards.OfType<PieceCard>().ToList();

    /// <summary>Répercute Grand maître et le Traité sur toutes les Pièces du joueur, une seule fois par Pièce.</summary>
    public static void ApplyDiscounts(Player player)
    {
        if (player.PlayerCombatState == null || player.Creature.CombatState is not { } combat)
        {
            return;
        }
        int discount = MomijiEvents.Listeners<IPromotionDiscount>(combat).Sum(d => d.PromotionDiscount(player));
        foreach (PieceCard piece in player.PlayerCombatState.AllCards.OfType<PieceCard>().ToList())
        {
            piece.ApplyDiscount(discount);
        }
    }

    /// <summary>Forme promue, avec l'amélioration et l'enchantement de la Pièce.</summary>
    private static CardModel CreateForm(PieceCard piece)
    {
        CardModel form = piece.Owner.Creature.CombatState!.CreateCard(piece.PromotedForm, piece.Owner);
        if (piece.IsUpgraded)
        {
            CardCmd.Upgrade(form, CardPreviewStyle.None);
        }
        if (piece.Enchantment is { } enchantment)
        {
            EnchantmentModel copy = ModelDb.GetById<EnchantmentModel>(enchantment.Id).ToMutable();
            if (copy.CanEnchant(form))
            {
                CardCmd.Enchant(copy, form, enchantment.Amount);
            }
        }
        return form;
    }
}
