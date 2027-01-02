using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using KoishiKomeiji.Core;

namespace KoishiKomeiji;

[ModInitializer(nameof(Initialize))]
public static class KoishiMod
{
    public const string ModId = "KoishiKomeiji";

    internal static ModLogger Logger { get; } = ModLogger.For(ModId);

    private static void Initialize()
    {
        CharacterRegistry.Add<Koishi>(ModId);

        Harmony harmony = new("ausaryu.koishi");
        harmony.PatchAll(typeof(KoishiMod).Assembly);
        Logger.Info($"loaded ({harmony.GetPatchedMethods().Count()} game methods patched).");
    }
}
