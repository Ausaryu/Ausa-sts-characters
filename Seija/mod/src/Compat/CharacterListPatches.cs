using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Saves.Managers;
using SeijaKijin.Cards;
using SeijaKijin.Relics;

namespace SeijaKijin.Compat;

// The places where the game lists its characters one by one instead of asking ModelDb.

/// <summary>Seija has no epoch to unlock, and the game throws on a character it does not know.</summary>
[HarmonyPatch]
internal static class EpochPatches
{
    // Several [HarmonyPatch("name")] on one method merge into one target: list them here instead.
    private static IEnumerable<MethodBase> TargetMethods() =>
        new[] { "CheckFifteenElitesDefeatedEpoch", "CheckFifteenBossesDefeatedEpoch", "ObtainCharUnlockEpoch" }
            .Select(name => (MethodBase)AccessTools.Method(typeof(ProgressSaveManager), name));

    private static bool Prefix(Player localPlayer) => localPlayer.Character is not Seija;
}

[HarmonyPatch(typeof(ArchaicTooth), "TranscendenceUpgrades", MethodType.Getter)]
internal static class ArchaicToothPatch
{
    private static void Postfix(Dictionary<ModelId, CardModel> __result)
    {
        __result[ModelDb.Card<SeijaReverseNeedle>().Id] = ModelDb.Card<SeijaTrueReverseNeedle>();
    }
}

[HarmonyPatch(typeof(TouchOfOrobas), "RefinementUpgrades", MethodType.Getter)]
internal static class TouchOfOrobasPatch
{
    private static void Postfix(Dictionary<ModelId, RelicModel> __result)
    {
        __result[ModelDb.Relic<SeijaCrackedMirror>().Id] = ModelDb.Relic<SeijaFlawlessMirror>();
    }
}

[HarmonyPatch(typeof(ColorfulPhilosophers), "CardPoolColorOrder", MethodType.Getter)]
internal static class ColorfulPhilosophersPatch
{
    private static void Postfix(ref IEnumerable<CardPoolModel> __result)
    {
        __result = __result.Append(ModelDb.CardPool<SeijaCardPool>());
    }
}
