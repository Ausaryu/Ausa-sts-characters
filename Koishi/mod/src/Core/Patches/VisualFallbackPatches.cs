using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace KoishiKomeiji.Core.Patches;

/// <summary>
/// Rewrites the resource paths of <see cref="IVisualFallback"/> models: every non abstract string getter of the model
/// base classes gets a postfix, which only acts on instances implementing the interface.
/// </summary>
/// <remarks>
/// Adapted from <c>VisualAliasPatches</c> of the ClassicMode mod by Ausaryu (github.com/Ausaryu/SlayTheSpire2Classic),
/// reused with the author's permission.
/// </remarks>
[HarmonyPatch]
internal static class VisualFallbackPatches
{
    internal static readonly Type[] PatchedTypes =
    {
        typeof(CharacterModel), typeof(PowerModel), typeof(CardModel), typeof(RelicModel), typeof(PotionModel),
        typeof(CardPoolModel), typeof(RelicPoolModel), typeof(PotionPoolModel), typeof(OrbModel),
    };

    private static IEnumerable<MethodBase> TargetMethods() =>
        PatchedTypes
            .SelectMany(t => t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(p => p.PropertyType == typeof(string) && p.GetMethod is { IsAbstract: false } && p.GetIndexParameters().Length == 0)
            .Select(p => (MethodBase)p.GetMethod!);

    private static void Postfix(object __instance, ref string __result)
    {
        if (__instance is IVisualFallback fallback && __instance is AbstractModel model && __result is not null)
        {
            __result = Rewrite(__result, model.Id.Entry, fallback.FallbackVisualEntry);
        }
    }

    /// <summary>
    /// Replaces <paramref name="ownEntry"/> by <paramref name="fallbackEntry"/> in a resource path the mod does not
    /// provide, and in a sound event. Any other string (text, color name...) is returned unchanged.
    /// </summary>
    internal static string Rewrite(string value, string ownEntry, string fallbackEntry)
    {
        if (!value.Contains(ownEntry, StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        bool sound = value.StartsWith("event:/", StringComparison.Ordinal);
        bool missingResource = value.StartsWith("res://", StringComparison.Ordinal) && !ModResources.Exists(value);
        if (!sound && !missingResource)
        {
            return value;
        }

        return value
            .Replace(ownEntry.ToLowerInvariant(), fallbackEntry.ToLowerInvariant(), StringComparison.Ordinal)
            .Replace(ownEntry.ToUpperInvariant(), fallbackEntry.ToUpperInvariant(), StringComparison.Ordinal)
            .Replace(ownEntry, fallbackEntry, StringComparison.OrdinalIgnoreCase);
    }
}
