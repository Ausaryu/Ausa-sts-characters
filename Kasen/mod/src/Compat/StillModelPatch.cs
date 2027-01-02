using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace KasenIbaraki.Compat;

/// <summary>The shop plays Spine animations on the first child of a character. Hers is a still picture.</summary>
[HarmonyPatch(typeof(NMerchantCharacter))]
internal static class StillModelPatch
{
    private static bool IsAnimated(NMerchantCharacter character) => !character.HasNode("KasenStill");

    [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter._Ready))]
    private static bool Ready(NMerchantCharacter __instance) => IsAnimated(__instance);

    [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter.PlayAnimation))]
    private static bool PlayAnimation(NMerchantCharacter __instance) => IsAnimated(__instance);
}
