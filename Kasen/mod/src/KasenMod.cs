using HarmonyLib;
using KasenIbaraki.Cards;
using KasenIbaraki.Core;
using KasenIbaraki.Relics;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace KasenIbaraki;

[ModInitializer(nameof(Initialize))]
public static class KasenMod
{
    public const string ModId = "Kasen";

    internal static ModLogger Logger { get; } = ModLogger.For(ModId);

    private static void Initialize()
    {
        CharacterRegistry.Add<Kasen>(ModId);

        // Every relic and card needs a pool, even those which only their own effects can give.
        foreach (Type relic in new[]
                 {
                     typeof(KasenCelestialFlute), typeof(KasenTiger), typeof(KasenEagle), typeof(KasenRaiju), typeof(KasenYoungDragon),
                     typeof(KasenBandagedArm),
                 })
        {
            ModHelper.AddModelToPool(typeof(EventRelicPool), relic);
        }

        foreach (Type card in typeof(KasenMod).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(AnimalChoice))))
        {
            ModHelper.AddModelToPool(typeof(TokenCardPool), card);
        }

        Harmony harmony = new("ausaryu.kasen");
        harmony.PatchAll(typeof(KasenMod).Assembly);
        Logger.Info($"loaded ({harmony.GetPatchedMethods().Count()} game methods patched).");
    }
}
