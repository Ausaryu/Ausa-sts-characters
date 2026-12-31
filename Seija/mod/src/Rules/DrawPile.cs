namespace SeijaKijin.Rules;

public static class DrawPile
{
    /// <summary>Puts cards from the bottom of the draw pile into the hand, shuffling when it is empty like a draw does.</summary>
    public static async Task TakeFromBottom(PlayerChoiceContext context, Player player, int count)
    {
        for (int i = 0; i < count && PileType.Hand.GetPile(player).Cards.Count < CardPile.MaxCardsInHand; i++)
        {
            await CardPileCmd.ShuffleIfNecessary(context, player);
            if (PileType.Draw.GetPile(player).Cards.LastOrDefault() is not { } card)
            {
                return;
            }

            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}
