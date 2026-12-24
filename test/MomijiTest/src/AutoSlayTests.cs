using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.AutoSlay;
using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace MomijiTest;

/// <summary>Partie complète par l'AutoSlay du jeu, avec Hero. Le lanceur juge le résultat d'après autoslay.log.</summary>
public static class AutoSlayTests
{
    public static bool Active { get; private set; }

    public static void Start(string seed, string? logFile)
    {
        Active = true;
        new AutoSlayer().Start(seed, null, logFile ?? System.Environment.GetEnvironmentVariable("MOMIJI_TEST_OUT") + ".autoslay");
    }

    [HarmonyPatch("MegaCrit.Sts2.Core.AutoSlay.Launchers.ModeScreen", "SelectRandomCharacterAsync")]
    private static class SelectDoremy
    {
        private static bool Prefix(Control screen, ref Task __result)
        {
            NCharacterSelectButton button = UiHelper.FindAll<NCharacterSelectButton>(screen).First(b => b.Character is MomijiInubashiri);
            button.UnlockIfPossible();
            Report.Check("Hero on the character select screen", !button.IsLocked);
            button.Select();
            __result = Task.Delay(200);
            return false;
        }
    }
}
