using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace KoishiKomeiji.Core.Patches;

// ModelDb.AllCharacters builds a new array of the six game characters at every call: append the registered ones.
// Every list derived from it (card, relic and potion pools, unlocks, select screen) then includes them.
[HarmonyPatch(typeof(ModelDb), nameof(ModelDb.AllCharacters), MethodType.Getter)]
internal static class AllCharactersPatch
{
    private static void Postfix(ref IEnumerable<CharacterModel> __result)
    {
        __result = CharacterRegistry.AppendTo(__result);
    }
}

// Once the model database exists, check in the running game that every registered character finds its resources.
[HarmonyPatch(typeof(ModelDb), nameof(ModelDb.Init))]
internal static class ModelDbInitPatch
{
    private static void Postfix()
    {
        ContentCheck.Run();
    }
}
