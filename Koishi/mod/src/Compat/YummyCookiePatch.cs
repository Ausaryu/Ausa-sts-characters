using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace KoishiKomeiji.Compat;

/// <summary>The cookie takes the shape of its owner, from a list of the official characters.</summary>
[HarmonyPatch(typeof(YummyCookie), "IconBaseName", MethodType.Getter)]
internal static class YummyCookiePatch
{
    private static void Postfix(YummyCookie __instance, CharacterModel? ____cachedRandomCharacter, ref string __result)
    {
        CharacterModel? shape = __instance.IsCanonical || __instance.Owner == null ? ____cachedRandomCharacter : __instance.Owner.Character;
        if (shape is Koishi)
        {
            __result = "yummy_cookie_ironclad";
        }
    }
}
