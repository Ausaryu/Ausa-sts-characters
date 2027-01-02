using MegaCrit.Sts2.Core.Entities.Relics;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Relics;

public sealed class KoishiClosedThirdEye : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    // Before the first hand is drawn, or the draw could leave no such card in the pile.
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner || player.PlayerCombatState is not { TurnNumber: 1 })
        {
            return;
        }

        List<UnconsciousCard> cards = PileType.Draw.GetPile(player).Cards.OfType<UnconsciousCard>().ToList();
        if (player.RunState.Rng.CombatCardSelection.NextItem(cards) is { } card)
        {
            Flash();
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}
