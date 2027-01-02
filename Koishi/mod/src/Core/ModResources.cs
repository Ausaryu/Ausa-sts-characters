using System;
using System.Collections.Generic;
using Godot;

namespace KoishiKomeiji.Core;

/// <summary>
/// Paths to the resources a mod ships in its <c>.pck</c>. The core build packs the folder <c>src/&lt;Id&gt;/pck/</c>
/// of a mod into <c>&lt;Id&gt;.pck</c>: a file <c>pck/a/b.png</c> becomes <c>res://a/b.png</c> in the game.
/// Keep your own files under <c>pck/&lt;Id&gt;/</c>, so they never collide with the game or another mod;
/// use other folders only to fill a path the game computes from a model id (character icons, energy icons).
/// </summary>
public static class ModResources
{
    private static readonly Dictionary<string, bool> s_exists = new Dictionary<string, bool>(StringComparer.Ordinal);
    private static Func<string, bool> s_checker = path => ResourceLoader.Exists(path);

    // The game resource loader needs the engine: the smoke test swaps it out.
    internal static Func<string, bool> Checker
    {
        get => s_checker;
        set
        {
            s_checker = value;
            s_exists.Clear();
        }
    }

    /// <summary>Path of a file the mod ships under <c>pck/&lt;modId&gt;/</c>, for example <c>res://MyMod/images/cards/strike.png</c>.</summary>
    /// <param name="modId">Id of the mod.</param>
    /// <param name="relativePath">Path below the mod folder, with forward slashes.</param>
    public static string Path(string modId, string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        return $"res://{modId}/{relativePath.TrimStart('/')}";
    }

    /// <summary>True if the game can load this resource (cached: the packs do not change while the game runs).</summary>
    public static bool Exists(string resourcePath)
    {
        if (!s_exists.TryGetValue(resourcePath, out bool exists))
        {
            exists = s_checker(resourcePath);
            s_exists[resourcePath] = exists;
        }

        return exists;
    }
}
