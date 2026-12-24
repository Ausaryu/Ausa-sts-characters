using BaseLib.Patches.Content;

namespace Momiji.Core;

public static class MomijiKeywords
{
    /// <summary>Repérée : posé par le Guet sur les cartes gardées, retiré quand la carte quitte la pioche et la main.</summary>
    [CustomEnum]
    [KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword Spotted;
}
