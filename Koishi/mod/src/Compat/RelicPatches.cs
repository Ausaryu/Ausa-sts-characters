using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using KoishiKomeiji.Relics;

namespace KoishiKomeiji.Compat;

/// <summary>Koishi has no use for Ice Cream: the end of the turn takes the energy to make Instinct of it.</summary>
/// <remarks>The relics only one player can get come from a bag of their own. The chests have a bag for everyone.</remarks>
[HarmonyPatch(typeof(RelicGrabBag), nameof(RelicGrabBag.Populate), typeof(Player), typeof(Rng))]
internal static class NoIceCreamPatch
{
    private static void Postfix(RelicGrabBag __instance, Player player, List<RelicModel>? ____originalRelics)
    {
        if (player.Character is Koishi)
        {
            __instance.Remove<IceCream>();
            // The bag can be filled again from there.
            ____originalRelics?.RemoveAll(relic => relic is IceCream);
        }
    }
}

/// <summary>For the chests, and for a run saved by an older version. It stays if another character can take it.</summary>
[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.IsAllowed))]
internal static class NoIceCreamInChestsPatch
{
    private static void Postfix(RelicModel __instance, IRunState runState, ref bool __result)
    {
        if (__instance is IceCream && runState.Players.Count > 0 && runState.Players.All(player => player.Character is Koishi))
        {
            __result = false;
        }
    }
}

/// <summary>The relic improves the starter relics from a list of the official characters.</summary>
[HarmonyPatch(typeof(TouchOfOrobas), nameof(TouchOfOrobas.GetUpgradedStarterRelic))]
internal static class TouchOfOrobasPatch
{
    private static void Postfix(RelicModel starterRelic, ref RelicModel __result)
    {
        if (starterRelic is KoishiClosedThirdEye)
        {
            __result = ModelDb.Relic<KoishiDreamingThirdEye>();
        }
    }
}
