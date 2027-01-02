namespace KoishiKomeiji.Core;

/// <summary>
/// A mod model (character, power, relic...) that borrows the visuals and sounds of a game model for the resources it
/// does not ship yet. The game computes resource paths from the model id: <c>creature_visuals/my_hero</c>,
/// <c>ui/top_panel/character_icon_my_hero.png</c>... For a model implementing this interface, the core rewrites
/// such a path to the borrowed model (<c>creature_visuals/ironclad</c>) when the mod does not provide the resource,
/// and always for FMOD sound events. A resource present in the mod <c>.pck</c> is used as is.
/// </summary>
/// <remarks>
/// Adapted from <c>IVisualAlias</c> of the ClassicMode mod by Ausaryu (github.com/Ausaryu/SlayTheSpire2Classic),
/// reused with the author's permission. ClassicMode always rewrites; the core only fills the missing resources.
/// </remarks>
public interface IVisualFallback
{
    /// <summary>Id entry of the game model whose resources fill the gaps, for example "IRONCLAD" or "SLIPPERY_POWER".</summary>
    string FallbackVisualEntry { get; }
}
