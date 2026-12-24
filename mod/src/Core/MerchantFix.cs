using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace Momiji.Core;

/// <summary>
/// Le jeu lance une animation Spine sur tout personnage chez le marchand. Momiji utilise un squelette Godot :
/// sans ce filtre, une exception est consignée à chaque boutique.
/// </summary>
[HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready))]
internal static class MerchantFix
{
    private static bool Prefix(NMerchantCharacter __instance) =>
        __instance.GetChildOrNull<Node>(0)?.GetClass() == "SpineSprite";
}
