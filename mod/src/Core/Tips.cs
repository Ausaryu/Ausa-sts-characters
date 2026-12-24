using Momiji.Cards;

namespace Momiji.Core;

[Flags]
public enum Tip
{
    None = 0,
    Scout = 1,
    Scent = 2,
    Riposte = 4,
    Promote = 8,
    Advance = 16,
    Spotted = 32,
    Pawn = 64,
}

/// <summary>Bulles d'aide des mécaniques de Momiji.</summary>
public static class Tips
{
    private static HoverTip Text(string key) =>
        new(new LocString("static_hover_tips", $"{MomijiMod.Prefix}{key}.title"), new LocString("static_hover_tips", $"{MomijiMod.Prefix}{key}.description"));

    public static IEnumerable<IHoverTip> For(Tip tips)
    {
        if (tips.HasFlag(Tip.Scout))
        {
            yield return Text("SCOUT");
        }
        if (tips.HasFlag(Tip.Scout) || tips.HasFlag(Tip.Spotted))
        {
            yield return HoverTipFactory.FromKeyword(MomijiKeywords.Spotted);
        }
        if (tips.HasFlag(Tip.Scent))
        {
            yield return HoverTipFactory.FromPower<ScentPower>();
        }
        if (tips.HasFlag(Tip.Riposte))
        {
            yield return HoverTipFactory.FromPower<RipostePower>();
        }
        if (tips.HasFlag(Tip.Advance))
        {
            yield return Text("ADVANCE");
        }
        if (tips.HasFlag(Tip.Promote) || tips.HasFlag(Tip.Advance))
        {
            yield return Text("PROMOTE");
        }
        if (tips.HasFlag(Tip.Pawn))
        {
            yield return HoverTipFactory.FromCard<Pawn>();
        }
    }
}
