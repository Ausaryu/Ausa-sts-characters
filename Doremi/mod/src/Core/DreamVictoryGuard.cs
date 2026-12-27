using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;

namespace Doremi.Core;

/// <summary>
/// Le jeu laisse une carte où elle est quand le combat est gagné, mais il le décide avec CardPile.IsCombatPile, dont le
/// patch de BaseLib est sauté sur certains PC. Une carte qui tue le dernier ennemi entrait alors dans le Songe chez un
/// joueur et pas chez un autre : divergence, et déconnexion en multijoueur.
/// </summary>
[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Add), typeof(IEnumerable<CardModel>), typeof(CardPile), typeof(CardPilePosition), typeof(AbstractModel), typeof(bool), typeof(bool))]
internal static class DreamVictoryGuard
{
    private static bool Prefix(IEnumerable<CardModel> cards, CardPile newPile, ref Task<IReadOnlyList<CardPileAddResult>> __result)
    {
        if (newPile.Type != DreamPile.Dream || !CombatManager.Instance.IsOverOrEnding)
        {
            return true;
        }
        __result = Task.FromResult<IReadOnlyList<CardPileAddResult>>([.. cards.Select(card => new CardPileAddResult { cardAdded = card, success = false })]);
        return false;
    }
}
