using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace KoishiKomeiji.Compat;

/// <summary>
/// What the Ancients and the Architect say to Koishi. The dialogues are read from the texts themselves:
/// <c>NEOW.talk.KOISHI.0-0.ancient</c> is the first line of the first one.
/// </summary>
[HarmonyPatch(typeof(AncientDialogueSet), nameof(AncientDialogueSet.PopulateLocKeys))]
internal static class AncientDialoguePatch
{
    private const string Architect = "THE_ARCHITECT";

    private static void Prefix(AncientDialogueSet __instance, string ancientEntry)
    {
        string character = ModelDb.GetId<Koishi>().Entry;
        int[] visits = ancientEntry == Architect ? [0, 1, 2] : [0, 1, 4];
        List<string> voices = __instance.GetAllDialogues()
            .SelectMany(dialogue => dialogue.Lines)
            .Select(line => line.GetSfxOrFallbackPath())
            .Where(path => path != AncientDialogueLine.sfxFallbackPath)
            .Distinct()
            .ToList();

        List<AncientDialogue> dialogues = [];
        while (dialogues.Count < visits.Length)
        {
            string[] lines = Lines($"{ancientEntry}.talk.{character}.{dialogues.Count}", voices).ToArray();
            if (lines.Length == 0)
            {
                break;
            }

            dialogues.Add(new AncientDialogue(lines)
            {
                VisitIndex = visits[dialogues.Count],
                EndAttackers = ancientEntry == Architect ? ArchitectAttackers.Both : ArchitectAttackers.None,
            });
        }

        if (dialogues.Count > 0)
        {
            __instance.CharacterDialogues[character] = dialogues;
        }
    }

    /// <summary>The sound of each line of a dialogue: a voice of the Ancient, or the default one for the character.</summary>
    private static IEnumerable<string> Lines(string dialogueKey, List<string> voices)
    {
        for (int i = 0; ; i++)
        {
            string key = $"{dialogueKey}-{i}";
            if (Exists(key, "ancient"))
            {
                yield return voices.Count > 0 ? voices[i % voices.Count] : "";
            }
            else if (Exists(key, "char"))
            {
                yield return "";
            }
            else
            {
                yield break;
            }
        }
    }

    private static bool Exists(string key, string speaker) =>
        LocString.Exists("ancients", $"{key}.{speaker}") || LocString.Exists("ancients", $"{key}r.{speaker}");
}
