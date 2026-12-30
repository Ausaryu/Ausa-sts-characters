using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.RelicPools;
using SeijaKijin.Core;
using SeijaKijin.Relics;

namespace SeijaKijin;

[ModInitializer(nameof(Initialize))]
public static class SeijaMod
{
    public const string ModId = "Seija";

    internal static ModLogger Logger { get; } = ModLogger.For(ModId);

    private static void Initialize()
    {
        CharacterRegistry.Add<Seija>(ModId);

        // Only reachable through Touch of Orobas, but every relic needs a pool.
        ModHelper.AddModelToPool(typeof(EventRelicPool), typeof(SeijaFlawlessMirror));

        Harmony harmony = new("ausaryu.seija");
        harmony.PatchAll(typeof(SeijaMod).Assembly);
        Logger.Info($"loaded ({harmony.GetPatchedMethods().Count()} game methods patched).");
    }
}
