using BaseLib.Patches.Content;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;

namespace Doremi.Core;

/// <summary>
/// BaseLib ajoute le Songe à la liste des piles au moment où le jeu la crée. Un mod qui crée lui-même cette liste
/// (Newcomer le fait) saute cette étape : une carte du Songe n'a alors plus de pile, et le premier tour plante.
/// On remet donc le Songe dans la liste s'il y manque.
/// </summary>
[HarmonyPatch(typeof(PlayerCombatState), nameof(PlayerCombatState.AllPiles), MethodType.Getter)]
internal static class DreamPileGuard
{
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(PlayerCombatState __instance, ref CardPile[]? ____piles, ref IReadOnlyList<CardPile> __result)
    {
        for (int i = 0; i < __result.Count; i++)
        {
            if (__result[i].Type == DreamPile.Dream)
            {
                return;
            }
        }
        if (CustomPiles.GetCustomPile(__instance, DreamPile.Dream) is { } dream)
        {
            ____piles = [.. __result, dream];
            __result = ____piles;
        }
    }
}
