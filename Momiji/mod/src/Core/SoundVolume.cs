using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Saves;

namespace Momiji.Core;

/// <summary>
/// Le jeu met au carré le curseur « effets » avant de l'appliquer à ses sons ; BaseLib, qui joue les nôtres, l'applique
/// tel quel. À 50 %, ils sortaient donc 6 dB trop fort. On ajoute le facteur manquant, avant que BaseLib ne prenne la main.
/// </summary>
[HarmonyPatch(typeof(NAudioManager), nameof(NAudioManager.PlayOneShot), typeof(string), typeof(Dictionary<string, float>), typeof(float))]
internal static class SoundVolume
{
    [HarmonyPrefix, HarmonyPriority(Priority.First)]
    private static void Prefix(string path, ref float volume)
    {
        if (path.StartsWith("res://Momiji/"))
        {
            volume *= SaveManager.Instance.SettingsSave.VolumeSfx;
        }
    }
}
