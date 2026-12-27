using Doremi.Cards;

namespace Doremi.Core;

/// <summary>Opérations sur le Songe : Rêver, Réveiller, Dévorer, ajouter des Moutons.</summary>
public static class DreamCmd
{
    private static LocString Prompt(string key) => new("card_selection", DoremiMod.Prefix + key);

    public static IReadOnlyList<CardModel> Cards(Player player) =>
        CardPile.Get(DreamPile.Dream, player)?.Cards ?? Array.Empty<CardModel>();

    public static int Count(Player? player) => player?.PlayerCombatState == null ? 0 : Cards(player).Count;

    public static int CountSheep(Player? player) => player?.PlayerCombatState == null ? 0 : Cards(player).Count(c => c is Sheep);

    public static async Task Put(IEnumerable<CardModel> cards)
    {
        List<CardModel> list = cards.ToList();
        if (list.Count > 0)
        {
            await CardPileCmd.Add(list, DreamPile.Dream);
        }
    }

    /// <summary>Rêver N : place des cartes de la main dans le Songe. Renvoie les cartes placées.</summary>
    public static async Task<List<CardModel>> FromHand(PlayerChoiceContext ctx, Player player, int count, AbstractModel source, bool upTo = false)
    {
        CardSelectorPrefs prefs = upTo
            ? new CardSelectorPrefs(Prompt("TO_DREAM_UP_TO"), 0, count)
            : new CardSelectorPrefs(Prompt("TO_DREAM"), count);
        List<CardModel> cards = (await CardSelectCmd.FromHand(ctx, player, prefs, null, source)).ToList();
        await Put(cards);
        return cards;
    }

    /// <summary>Dévorer N : Épuise (ou défausse, avec Tisse-rêves) jusqu'à N cartes du Songe, au choix du joueur. Renvoie les cartes Dévorées.</summary>
    public static async Task<List<CardModel>> Devour(PlayerChoiceContext ctx, Player player, int max)
    {
        if (Count(player) == 0)
        {
            return [];
        }
        CardSelectorPrefs prefs = new(Prompt("TO_DEVOUR"), 0, Math.Min(max, Count(player)));
        List<CardModel> cards = (await CardSelectCmd.FromCombatPile(ctx, DreamPile.Dream.GetPile(player), player, prefs)).ToList();
        return await DevourCards(ctx, player, cards);
    }

    public static Task<List<CardModel>> DevourAll(PlayerChoiceContext ctx, Player player, Func<CardModel, bool>? filter = null) =>
        DevourCards(ctx, player, Cards(player).Where(filter ?? (_ => true)).ToList());

    private static async Task<List<CardModel>> DevourCards(PlayerChoiceContext ctx, Player player, List<CardModel> cards)
    {
        List<CardModel> devoured = [];
        if (cards.Count > 0)
        {
            DreamVfx.Devour(player.Creature);
        }
        foreach (CardModel card in cards)
        {
            if (CombatManager.Instance.IsOverOrEnding)
            {
                break;
            }
            if (card.Pile?.Type != DreamPile.Dream)
            {
                continue;
            }
            if (player.Creature.HasPower<DreamweaverPower>())
            {
                await CardPileCmd.Add(card, PileType.Discard);
            }
            else
            {
                await CardCmd.Exhaust(ctx, card);
            }
            devoured.Add(card);
            if (card is DoremiCard own)
            {
                await own.OnDevoured(ctx);
            }
            await DreamEvents.Raise(player.Creature.CombatState, l => l.AfterDevoured(ctx, player, card));
        }
        return devoured;
    }

    /// <summary>Réveille les N plus anciennes cartes du Songe. Les Moutons ne se réveillent pas : ils attendent d'être Dévorés.</summary>
    public static async Task AwakenNext(PlayerChoiceContext ctx, Player player, int count)
    {
        foreach (CardModel card in Cards(player).Where(c => c is not Sheep).Take(count).ToList())
        {
            await Awaken(ctx, card);
        }
    }

    /// <summary>Réveille une carte : elle va en main et coûte 1 de moins ce tour (0 avec <paramref name="free"/> ou Rêve lucide).</summary>
    public static async Task Awaken(PlayerChoiceContext ctx, CardModel card, bool free = false)
    {
        if (CombatManager.Instance.IsOverOrEnding || card.Pile?.Type != DreamPile.Dream)
        {
            return;
        }
        Player player = card.Owner;
        DreamVfx.Awaken(player.Creature);
        await CardPileCmd.Add(card, PileType.Hand);
        // Main pleine : le jeu envoie la carte dans la défausse. Elle s'est réveillée, mais la réduction n'a plus d'objet.
        if (card.Pile?.Type == PileType.Hand && !card.EnergyCost.CostsX)
        {
            if (free || player.Creature.HasPower<LucidDreamPower>())
            {
                card.EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
            }
            else
            {
                card.EnergyCost.AddThisTurnOrUntilPlayed(-1, reduceOnly: true);
            }
            card.InvokeEnergyCostChanged();
        }
        player.Creature.GetPower<DreamscapePower>()?.NoteAwakened(card);
        if (card is DoremiCard own)
        {
            await own.OnAwaken(ctx);
        }
        await DreamEvents.Raise(player.Creature.CombatState, l => l.AfterAwakened(ctx, card));
    }

    public static async Task AddSheep(Player owner, int count, PileType pile, bool upgraded = false, Player? creator = null)
    {
        ICombatState? combat = owner.Creature.CombatState;
        if (combat == null || count <= 0 || CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }
        List<CardModel> sheep = [];
        for (int i = 0; i < count; i++)
        {
            CardModel card = combat.CreateCard<Sheep>(owner);
            if (upgraded)
            {
                CardCmd.Upgrade(card, CardPreviewStyle.None);
            }
            sheep.Add(card);
        }
        await CardPileCmd.AddGeneratedCardsToCombat(sheep, pile, creator ?? owner);
    }
}
