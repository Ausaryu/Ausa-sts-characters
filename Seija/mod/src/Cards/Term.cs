namespace SeijaKijin.Cards;

/// <summary>The words of the mechanic, explained beside the cards which use them.</summary>
[Flags]
public enum Term
{
    None = 0,
    TwoFaced = 1,
    Flip = 2,
}

public static class Terms
{
    public static IEnumerable<IHoverTip> HoverTips(Term terms)
    {
        foreach (Term term in Enum.GetValues<Term>())
        {
            if (term != Term.None && terms.HasFlag(term))
            {
                string key = "SEIJA_" + (term == Term.TwoFaced ? "TWO_FACED" : "FLIP");
                yield return new HoverTip(
                    new LocString("static_hover_tips", key + ".title"), new LocString("static_hover_tips", key + ".description"));
            }
        }
    }
}
