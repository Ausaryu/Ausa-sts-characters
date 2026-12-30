using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace MegaCrit.Sts2.Core.Modding
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ModInitializerAttribute(string initializerMethod) : Attribute
    {
        public string Method => initializerMethod;
    }

    public static class ModHelper
    {
        public static void AddModelToPool(Type pool, Type model) { }
    }
}

namespace MegaCrit.Sts2.Core.Saves.Runs
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SavedPropertyAttribute : Attribute;
}

namespace MegaCrit.Sts2.Core.Saves.Managers
{
    public sealed class ProgressSaveManager
    {
        private void CheckFifteenElitesDefeatedEpoch(Player localPlayer) { }
        private void CheckFifteenBossesDefeatedEpoch(Player localPlayer) { }
        private void ObtainCharUnlockEpoch(Player localPlayer, int act) { }
    }
}

namespace MegaCrit.Sts2.Core.Logging
{
    public enum LogLevel { Debug, Info, Warn, Error }

    public static class Log
    {
        public static void Debug(string text, int skipFrames = 2) { }
        public static void Info(string text, int skipFrames = 2) { }
        public static void Warn(string text, int skipFrames = 2) { }
        public static void Error(string text, int skipFrames = 2) { }
    }
}

namespace MegaCrit.Sts2.Core.Helpers
{
    public static class SceneHelper
    {
        public static string GetScenePath(string name) => $"res://scenes/{name}.tscn";
    }
}

namespace MegaCrit.Sts2.Core.Assets
{
    public sealed class AssetCache
    {
        public PackedScene GetScene(string path) => null!;
        public Texture2D GetTexture2D(string path) => null!;
    }

    public static class PreloadManager
    {
        public static AssetCache Cache { get; } = new();
    }

    public sealed class AtlasResourceLoader
    {
        private static string? GetFallbackPath(string atlasName, string spriteName) => null;
    }
}

namespace MegaCrit.Sts2.Core.Nodes.Vfx
{
    public enum VfxColor { Red, Green, Blue }
}

namespace MegaCrit.Sts2.Core.Nodes.Rooms
{
    public class NCombatRoom
    {
        public static NCombatRoom? Instance => null;
        public void PlaySplashVfx(Creature target, Color tint) { }
    }
}

namespace MegaCrit.Sts2.Core.Nodes.Cards
{
    public class NCard : Control
    {
        public Control Body => null!;
        public CardModel? Model => null;
        public void UpdateVisuals() { }
    }
}

namespace MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary
{
    public class NCardPoolFilter : Control
    {
        public new static class SignalName { public static readonly StringName Toggled = "Toggled"; }
    }

    public class NCardLibrary : Control
    {
        private NCardPoolFilter _foolFilter = null!;
        private readonly Dictionary<CharacterModel, NCardPoolFilter> _cardPoolFilters = [];
        private readonly Dictionary<NCardPoolFilter, Func<CardModel, bool>> _poolFilters = [];
        public override void _Ready() { }
    }
}

namespace MegaCrit.Sts2.Core.Entities.Ancients
{
    public enum ArchitectAttackers { None, Player, Architect, Both }

    public sealed class AncientDialogueLine
    {
        public const string sfxFallbackPath = "";
        public string GetSfxOrFallbackPath() => "";
    }

    public sealed class AncientDialogue(params string[] sfxPaths)
    {
        public IReadOnlyList<AncientDialogueLine> Lines => [.. sfxPaths.Select(_ => new AncientDialogueLine())];
        public int? VisitIndex { get; init; }
        public ArchitectAttackers EndAttackers { get; init; }
    }

    public sealed class AncientDialogueSet
    {
        public Dictionary<string, IReadOnlyList<AncientDialogue>> CharacterDialogues { get; init; } = [];
        public IEnumerable<AncientDialogue> GetAllDialogues() => CharacterDialogues.Values.SelectMany(d => d);
        public void PopulateLocKeys(string ancientEntry) { }
    }
}
