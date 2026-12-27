namespace Momiji.Core;

/// <summary>Guet : regarder le dessus de la pioche, défausser ce qu'on veut ; le reste devient Repéré.</summary>
public static class ScoutCmd
{
    private static LocString Prompt(string key) => new("card_selection", MomijiMod.Prefix + key);

    public static bool IsSpotted(CardModel card) => card.IsMutable && card.Keywords.Contains(MomijiKeywords.Spotted);

    public static void Spot(CardModel card)
    {
        if (!IsSpotted(card))
        {
            card.AddKeyword(MomijiKeywords.Spotted);
            card.InvokeEnergyCostChanged();
        }
    }

    /// <summary>Cartes Repérées en main, sans compter <paramref name="except"/>.</summary>
    public static int SpottedInHand(Player player, CardModel? except = null) =>
        player.PlayerCombatState == null ? 0 : PileType.Hand.GetPile(player).Cards.Count(c => c != except && IsSpotted(c));

    /// <summary>Guetter N. Renvoie les cartes gardées.</summary>
    public static async Task<IReadOnlyList<CardModel>> Scout(PlayerChoiceContext ctx, Player player, int count)
    {
        ICombatState? combat = player.Creature.CombatState;
        if (combat == null || CombatManager.Instance.IsOverOrEnding || count <= 0)
        {
            return [];
        }
        await CardPileCmd.ShuffleIfNecessary(ctx, player);
        count += MomijiEvents.Listeners<IScoutBonus>(combat).Sum(b => b.ExtraScout(player));
        CardPile draw = PileType.Draw.GetPile(player);
        List<CardModel> seen = draw.Cards.Take(count).ToList();
        if (seen.Count == 0)
        {
            return [];
        }
        CardSelectorPrefs prefs = new(Prompt("TO_SCOUT"), 0, seen.Count);
        List<CardModel> discarded = (await CardSelectCmd.FromSimpleGrid(ctx, seen, player, prefs)).ToList();
        if (discarded.Count > 0)
        {
            await CardCmd.Discard(ctx, discarded);
        }
        List<CardModel> kept = seen.Where(c => c.Pile == draw).ToList();
        kept.ForEach(Spot);
        await MomijiEvents.Raise(combat, l => l.AfterScouted(ctx, player, kept, discarded));
        return kept;
    }
}
