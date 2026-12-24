using Godot;
using MegaCrit.Sts2.Core.Helpers;

namespace Doremi.Core;

/// <summary>
/// Visuels, trouvés d'après l'identifiant (res://Doremi/images/…). Produits par scripts/card_art.py et scripts/icons.py.
/// Un élément sans image utilise une ressource du jeu en attendant.
/// </summary>
public static class Art
{
    private const string Root = "res://Doremi/images/";

    private static string Pick(string own, string placeholder) => ResourceLoader.Exists(own) ? own : placeholder;

    /// <summary>pillow_throw, sleepy_powder… : l'identifiant sans préfixe, en minuscules.</summary>
    private static string Key(AbstractModel model) => model.Id.Entry.Replace(DoremiMod.Prefix, "").ToLowerInvariant();

    public static string Card(CardModel card) => Pick($"{Root}cards/{Key(card)}.png", CardModel.MissingPortraitPath);

    public static string Power(PowerModel power, string vanilla) =>
        Pick($"{Root}powers/{Key(power)}.png", ImageHelper.GetImagePath($"atlases/power_atlas.sprites/{vanilla}.tres"));

    public static string Relic(RelicModel relic, string vanilla) =>
        Pick($"{Root}relics/{Key(relic)}.png", ImageHelper.GetImagePath($"atlases/relic_atlas.sprites/{vanilla}.tres"));

    /// <summary>Grandes versions (256 px) : effets, fiche détaillée.</summary>
    public static string BigPower(PowerModel power, string vanilla) => Pick($"{Root}powers/big/{Key(power)}.png", Power(power, vanilla));

    public static string BigRelic(RelicModel relic, string vanilla) => Pick($"{Root}relics/big/{Key(relic)}.png", Relic(relic, vanilla));

    public static string RelicOutline(RelicModel relic, string vanilla) =>
        Pick($"{Root}relics/{Key(relic)}_outline.png", ImageHelper.GetImagePath($"atlases/relic_outline_atlas.sprites/{vanilla}.tres"));

    public static string Potion(PotionModel potion, string vanilla) =>
        Pick($"{Root}potions/{Key(potion)}.png", ImageHelper.GetImagePath($"atlases/potion_atlas.sprites/{vanilla}.tres"));

    public static string? BigPotion(PotionModel potion) => Pick($"{Root}potions/big/{Key(potion)}.png", "") is { Length: > 0 } path ? path : null;

    public static string PotionOutline(PotionModel potion, string vanilla) =>
        Pick($"{Root}potions/{Key(potion)}_outline.png", ImageHelper.GetImagePath($"atlases/potion_outline_atlas.sprites/{vanilla}.tres"));
}
