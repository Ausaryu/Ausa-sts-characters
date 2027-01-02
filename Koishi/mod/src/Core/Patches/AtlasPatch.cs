using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;

namespace KoishiKomeiji.Core.Patches;

/// <summary>
/// The small icons of the game come from its atlases, which a mod cannot extend: a sprite missing from one of them is read
/// from <c>images/koishi/atlases/&lt;atlas&gt;/&lt;sprite&gt;.png</c> first.
/// </summary>
[HarmonyPatch(typeof(AtlasResourceLoader), "GetFallbackPath")]
internal static class AtlasPatch
{
    private static bool Prefix(string atlasName, string spriteName, ref string? __result)
    {
        string path = $"res://images/koishi/atlases/{atlasName}/{spriteName}.png";
        if (!ResourceLoader.Exists(path))
        {
            return true;
        }

        __result = path;
        return false;
    }
}
