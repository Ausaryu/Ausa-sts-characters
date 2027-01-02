using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using KoishiKomeiji.Powers;

namespace KoishiKomeiji.Rules;

/// <summary>The order of the hand, which the effects of cards can change.</summary>
public static class HandOrder
{
    /// <summary>Moves a card within the hand. Only from the effect of a card or a power, which the game runs on every machine.</summary>
    /// <param name="index">From the left, once the card is taken out.</param>
    /// <remarks>The card has moved when this returns. What the move triggers is in the task.</remarks>
    public static Task Move(CardModel card, int index)
    {
        CardPile hand = PileType.Hand.GetPile(card.Owner);
        hand.RemoveInternal(card, silent: true);
        hand.AddInternal(card, index, silent: true);
        Show(card.Owner);
        hand.InvokeContentsChanged();
        return card.Owner.Creature.GetPower<KoishiHatTrickPower>()?.OnCardMoved() ?? Task.CompletedTask;
    }

    public static Task MoveToFarLeft(CardModel card) => Move(card, 0);

    public static Task MoveToFarRight(CardModel card) => Move(card, PileType.Hand.GetPile(card.Owner).Cards.Count - 1);

    /// <summary>The player chooses a card of the hand, null if there is none.</summary>
    public static async Task<CardModel?> Choose(PlayerChoiceContext context, Player player, LocString prompt, Func<CardModel, bool>? filter = null)
    {
        // With a source, the chosen card would stay out of the hand on screen until the end of its effect.
        return (await CardSelectCmd.FromHand(context, player, new CardSelectorPrefs(prompt, 1), filter, null!)).FirstOrDefault();
    }

    /// <summary>The player chooses cards one by one, each put at the far left.</summary>
    public static async Task ChooseToFarLeft(PlayerChoiceContext context, Player player, LocString prompt, int count)
    {
        List<CardModel> moved = [];
        while (moved.Count < count && await Choose(context, player, prompt, card => !moved.Contains(card)) is { } chosen)
        {
            await MoveToFarLeft(chosen);
            moved.Add(chosen);
        }
    }

    /// <summary>Puts the cards on screen in the order of the pile. Those being dragged or chosen are elsewhere, and come back at their place.</summary>
    internal static void Show(Player player)
    {
        if (!LocalContext.IsMe(player) || NPlayerHand.Instance is not { } screen)
        {
            return;
        }

        int index = 0;
        foreach (CardModel card in PileType.Hand.GetPile(player).Cards)
        {
            if (screen.GetCardHolder(card) is NHandCardHolder holder && holder.GetParent() == screen.CardHolderContainer)
            {
                screen.CardHolderContainer.MoveChild(holder, index++);
            }
        }

        screen.ForceRefreshCardIndices();
    }
}

/// <summary>The game shows a card back from a choice at the far right, wherever it is in the hand.</summary>
[HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.Add))]
internal static class ShownOrderPatch
{
    private static void Postfix(NCard card)
    {
        if (card.Model is { Owner.Character: Koishi } model)
        {
            HandOrder.Show(model.Owner);
        }
    }
}
