using System.Reflection;
using System.Text.RegularExpressions;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Modding;

namespace KasenTest;

/// <summary>Chargement du mod, enregistrement des modèles, images et textes (eng et fra).</summary>
public static class BootTests
{
    public static void Run()
    {
        foreach (string id in new[] { "Kasen", "KasenTest" })
        {
            Report.Equal($"mod {id} loaded", ModLoadState.Loaded, ModManager.Mods.First(m => m.manifest?.id == id).state);
        }
        List<string> errors = Report.TakeErrors();
        Report.Check("no error logged during boot", errors.Count == 0, string.Join(" || ", errors));

        Assembly mod = typeof(KasenMod).Assembly;
        List<Type> types = mod.GetTypes().Where(t => !t.IsAbstract && typeof(AbstractModel).IsAssignableFrom(t)).ToList();
        List<Type> missing = types.Where(t => !ModelDb.Contains(t)).ToList();
        Report.Check($"{types.Count} models registered", missing.Count == 0, string.Join(", ", missing.Select(t => t.Name)));
        Report.Check("character in ModelDb.AllCharacters", ModelDb.AllCharacters.Any(c => c is KasenCharacter));

        List<CardModel> cards = ModelDb.CardPool<KasenCardPool>().AllCards.ToList();
        Report.Equal("cards in pool", 91, cards.Count);
        Report.Info("rarities " + string.Join(", ", cards.GroupBy(c => c.Rarity).Select(g => $"{g.Key}={g.Count()}")));
        Report.Equal("relics in pool", 8, ModelDb.RelicPool<KasenRelicPool>().AllRelics.Count());
        Report.Equal("potions in pool", 3, ModelDb.PotionPool<KasenPotionPool>().AllPotions.Count());

        string start = LocManager.Instance.Language;
        foreach (string language in new[] { "eng", "fra" })
        {
            LocManager.Instance.SetLanguage(language);
            Texts(language, types);
        }
        LocManager.Instance.SetLanguage(start);
    }

    private static void Texts(string language, List<Type> types)
    {
        CharacterModel kasen = ModelDb.Character<KasenCharacter>();
        Text(language, "character", () => string.Join(" / ", kasen.Title.GetFormattedText(), kasen.TitleObject.GetFormattedText(), new LocString("characters", kasen.Id.Entry + ".description").GetFormattedText()));
        foreach (CardModel canonical in CardTests.AllCards().Concat(ModelDb.AllCards.Where(c => c is AnimalChoice)))
        {
            foreach (bool upgraded in canonical is AnimalChoice ? new[] { false } : [false, true])
            {
                Text(language, $"card {canonical.Id.Entry}{(upgraded ? "+" : "")}", () =>
                {
                    CardModel card = canonical.ToMutable();
                    if (upgraded)
                    {
                        card.UpgradeInternal();
                        card.FinalizeUpgradeInternal();
                    }
                    Tips(card.HoverTips);
                    _ = card.Portrait;
                    string preview = upgraded || card is AnimalChoice ? "" : " || preview: " + Preview(canonical);
                    return $"{card.Title}: {card.GetDescriptionForPile(PileType.Deck)}{preview}";
                });
            }
        }
        foreach (Type type in types.Where(t => typeof(PowerModel).IsAssignableFrom(t)))
        {
            PowerModel power = ModelDb.DebugPower(type);
            Text(language, $"power {power.Id.Entry}", () =>
            {
                Tips([power.DumbHoverTip]);
                Report.Check($"{language} icon {power.Id.Entry}", power.Icon != null && power.BigIcon != null);
                return $"{power.Title.GetFormattedText()}: {power.DumbHoverTip.Description}";
            });
        }
        foreach (RelicModel relic in ModelDb.AllRelics.Where(r => r is KasenRelic))
        {
            Text(language, $"relic {relic.Id.Entry}", () =>
            {
                RelicModel copy = relic.ToMutable();
                Tips(copy.HoverTips);
                Report.Check($"{language} icon {relic.Id.Entry}", relic.Icon != null && relic.BigIcon != null);
                return $"{copy.Title.GetFormattedText()}: {copy.DynamicDescription.GetFormattedText()} / {copy.Flavor.GetFormattedText()}";
            });
        }
        foreach (PotionModel potion in ModelDb.PotionPool<KasenPotionPool>().AllPotions)
        {
            Text(language, $"potion {potion.Id.Entry}", () =>
            {
                PotionModel copy = potion.ToMutable();
                Tips(copy.HoverTips);
                Report.Check($"{language} icon {potion.Id.Entry}", potion.Image != null && potion.Outline != null);
                return $"{copy.Title.GetFormattedText()}: {copy.DynamicDescription.GetFormattedText()}";
            });
        }
    }

    private static string Preview(CardModel canonical)
    {
        CardModel card = canonical.ToMutable();
        card.UpgradeInternal();
        return card.GetDescriptionForUpgradePreview();
    }

    private static void Tips(IEnumerable<IHoverTip> tips)
    {
        foreach (HoverTip tip in tips.OfType<HoverTip>())
        {
            if (string.IsNullOrWhiteSpace(tip.Title) || string.IsNullOrWhiteSpace(tip.Description) || Broken(tip.Title + tip.Description))
            {
                throw new InvalidOperationException($"hover tip '{tip.Title}': '{tip.Description}'");
            }
        }
    }

    // Une accolade qui reste ou une clé brute dans le texte final : le formatage a échoué.
    private static bool Broken(string text) => text.Contains('{') || text.Contains('}') || Regex.IsMatch(text, @"KASEN[A-Z_]*\.");

    private static void Text(string language, string name, Func<string> build)
    {
        string text = "";
        string failure = "";
        Report.TakeErrors();
        try
        {
            text = build();
        }
        catch (Exception e)
        {
            failure = $"{e.GetType().Name}: {e.Message} at {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}";
        }
        List<string> errors = Report.TakeErrors();
        bool ok = failure == "" && errors.Count == 0 && text.Trim() != "" && !Broken(text);
        Report.Check($"{language} {name}", ok, $"{text} {failure} {string.Join(" || ", errors)}");
    }
}
