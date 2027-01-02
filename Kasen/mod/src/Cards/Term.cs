namespace KasenIbaraki.Cards;

/// <summary>The words of the mechanics, explained beside the cards which use them.</summary>
[Flags]
public enum Term
{
    None = 0,
    Order = 1,
    Hold = 2,
    Recall = 4,
    Vow = 8,
    Lapse = 16,
}

public static class Terms
{
    public static IEnumerable<IHoverTip> HoverTips(Term terms)
    {
        foreach (Term term in Enum.GetValues<Term>())
        {
            if (term != Term.None && terms.HasFlag(term))
            {
                string key = "KASEN_" + term.ToString().ToUpperInvariant();
                yield return new HoverTip(
                    new LocString("static_hover_tips", key + ".title"), new LocString("static_hover_tips", key + ".description"));
            }
        }
    }
}
