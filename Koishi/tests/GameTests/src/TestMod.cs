using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Modding;

namespace KoishiTest;

/// <summary>Point d'entrée. La suite est choisie par KOISHI_TEST (boot, cards:i/n:variante, mechanics, effects, uncommons, rares, items, visuals, rig, ending, autoslay:graine[:acte], multi).</summary>
[ModInitializer(nameof(Initialize))]
public static class TestMod
{
    public static void Initialize()
    {
        string? suite = System.Environment.GetEnvironmentVariable("KOISHI_TEST");
        if (string.IsNullOrEmpty(suite))
        {
            return;
        }
        new Harmony("KoishiTest").PatchAll(Assembly.GetExecutingAssembly());
        Report.Open();
        TaskHelper.RunSafely(Run(suite));
    }

    private static async Task Run(string suite)
    {
        string[] parts = suite.Split(':');
        try
        {
            await Bench.WaitUntil(() => NGame.Instance?.MainMenu != null && NGame.Instance.GameStartupComplete.IsCompleted, 60, "main menu");
            Report.Info($"main menu reached after {Report.Elapsed:0.0}s");
            switch (parts[0])
            {
                case "boot": BootTests.Run(); break;
                case "cards": await CardTests.Run(parts[1], parts.ElementAtOrDefault(2) ?? "rich"); break;
                case "mechanics": await MechanicsTests.Run(); break;
                case "effects": await EffectTests.Run(); break;
                case "uncommons": await EffectTests.RunUncommon(); break;
                case "rares": await EffectTests.RunRare(); break;
                case "items": await ItemTests.Run(); await EffectTests.RunItems(); break;
                case "visuals": await VisualTests.Run(); break;
                case "ending": await VisualTests.Ending(); break;
                case "rig": await RigTests.Run(); break;
                case "multi": MultiplayerTests.Start(); return;
                case "autoslay": AutoSlayTests.Start(parts[1], parts.ElementAtOrDefault(2)); return;
                default: Report.Check("suite", false, $"unknown suite {suite}"); break;
            }
        }
        catch (Exception e)
        {
            Report.Check("suite " + suite, false, "aborted: " + e);
        }
        Report.Close();
        // Quitter normalement bloque avec Harmony chargé ; le lanceur juge d'après la ligne DONE.
        System.Diagnostics.Process.GetCurrentProcess().Kill();
    }
}
