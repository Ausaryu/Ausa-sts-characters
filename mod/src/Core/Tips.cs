using Doremi.Cards;

namespace Doremi.Core;

[Flags]
public enum Tip
{
    None = 0,
    Dream = 1,
    Devour = 2,
    Drowsy = 4,
    Dozing = 8,
    Terror = 16,
    Sheep = 32,
    SheepPlus = 64,
}

/// <summary>Bulles d'aide des mécaniques de Doremy.</summary>
public static class Tips
{
    private static HoverTip Text(string key) =>
        new(new LocString("static_hover_tips", $"{DoremiMod.Prefix}{key}.title"), new LocString("static_hover_tips", $"{DoremiMod.Prefix}{key}.description"));

    public static IEnumerable<IHoverTip> For(Tip tips)
    {
        if (tips.HasFlag(Tip.Dream))
        {
            yield return Text("DREAM");
        }
        if (tips.HasFlag(Tip.Devour))
        {
            yield return Text("DEVOUR");
        }
        if (tips.HasFlag(Tip.Drowsy))
        {
            yield return HoverTipFactory.FromPower<DrowsyPower>();
        }
        if (tips.HasFlag(Tip.Dozing) || tips.HasFlag(Tip.Drowsy))
        {
            yield return HoverTipFactory.FromPower<DozingPower>();
        }
        if (tips.HasFlag(Tip.Terror))
        {
            yield return HoverTipFactory.FromPower<NightTerrorPower>();
        }
        if (tips.HasFlag(Tip.Sheep))
        {
            yield return HoverTipFactory.FromCard<Sheep>();
        }
        if (tips.HasFlag(Tip.SheepPlus))
        {
            yield return HoverTipFactory.FromCard<Sheep>(upgrade: true);
        }
    }
}
