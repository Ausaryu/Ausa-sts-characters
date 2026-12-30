using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using SeijaKijin;
using SmartFormat;
using SmartFormat.Core.Extensions;
using SmartFormat.Core.Settings;
using static RuleTests.Suite;

namespace RuleTests;

/// <summary>Les textes, les images et la composition du personnage.</summary>
internal static partial class ContentSet
{
    private static readonly string s_pck = Path.Combine(AppContext.BaseDirectory, "pck");
    private static readonly string[] s_languages = ["eng", "fra"];
    private static readonly Dictionary<string, string> s_texts = [];

    private static IEnumerable<T> Own<T>() where T : AbstractModel =>
        ModelDb.All.OfType<T>().Where(m => m.GetType().Assembly == typeof(Character).Assembly);

    public static void Register()
    {
        foreach (string file in Directory.GetFiles(Path.Combine(s_pck, "Seija/localization"), "*.json", SearchOption.AllDirectories))
        {
            string language = Path.GetFileName(Path.GetDirectoryName(file)!), table = Path.GetFileNameWithoutExtension(file);
            foreach ((string key, string text) in JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file))!)
            {
                s_texts[$"{language}/{table}/{key}"] = text;
            }
        }

        Test("content: the pool", () =>
        {
            List<CardModel> cards = ModelDb.CardPool<SeijaCardPool>().AllCards.ToList();
            Equal("4 basic, 10 common, 8 uncommon, 6 rare, 2 ancient",
                string.Join(", ", cards.GroupBy(c => c.Rarity).Select(g => $"{g.Count()} {g.Key.ToString().ToLowerInvariant()}")), "cards");
            Equal(9, cards.Count(c => c is TwoFacedCard), "two-faced cards");
            Equal(10, ModelDb.Character<Character>().StartingDeck.Count(), "starting deck");
            // Une récompense propose 3 cartes différentes d'une même rareté, une boutique 2 attaques, 2 compétences et 1 pouvoir.
            Equal(true, cards.Count(c => c.Type == CardType.Power && c.Rarity is CardRarity.Uncommon) >= 1, "a power for shops");
            return Task.CompletedTask;
        });

        Test("content: every language has the same keys", () =>
        {
            string[] Keys(string language) => s_texts.Keys.Where(k => k.StartsWith(language)).Select(k => k[4..]).Order().ToArray();
            string[] all = Keys(s_languages[0]);
            Equal("", string.Join(", ", all.Except(Keys("fra")).Concat(Keys("fra").Except(all))), "keys of only one language");
            return Task.CompletedTask;
        });

        Test("content: every text exists", () =>
        {
            List<string> keys = [];
            keys.AddRange(Own<CardModel>().SelectMany(m => Keys("cards", m, "title", "description")));
            keys.AddRange(Own<PowerModel>().SelectMany(m => Keys("powers", m, "title", "description", "smartDescription")));
            keys.AddRange(Own<RelicModel>().SelectMany(m => Keys("relics", m, "title", "description", "flavor")));
            keys.AddRange(Own<PotionModel>().SelectMany(m => Keys("potions", m, "title", "description")));
            keys.AddRange(Own<CharacterModel>().SelectMany(m => Keys("characters", m, "title", "titleObject", "description", "unlockText")));
            keys.AddRange(Own<CardModel>().SelectMany(c => c.HoverTips).OfType<HoverTip>().SelectMany(t => new[] { t.Title, t.Description })
                .Where(s => s.Key.Contains("SEIJA")).Select(s => $"{s.Table}/{s.Key}"));
            keys.AddRange(["card_selection/SEIJA_TO_SWAP", "card_selection/SEIJA_TO_TURN_CONTRARY"]);
            Equal("", string.Join(", ", s_languages.SelectMany(l => keys.Distinct().Select(k => $"{l}/{k}")).Where(k => !s_texts.ContainsKey(k))), "missing");
            HashSet<string> known = [.. keys];
            Equal("", string.Join(", ", s_texts.Keys.Select(k => k[4..]).Where(k => Regex.IsMatch(k, "^(cards|powers|relics|potions)/") && !known.Contains(k)).Distinct()), "unused");
            return Task.CompletedTask;
        });

        Test("content: every image exists", () =>
        {
            List<string> paths = [];
            foreach (string id in Own<CardModel>().Select(Name)) paths.AddRange([$"packed/card_portraits/seija/{id}", $"seija/atlases/card_atlas/seija/{id}"]);
            foreach (string id in Own<PowerModel>().Select(Name)) paths.AddRange([$"powers/{id}", $"seija/atlases/power_atlas/{id}"]);
            foreach (string id in Own<RelicModel>().Select(Name).Append("yummy_cookie_seija"))
                paths.AddRange([$"relics/{id}", $"seija/atlases/relic_atlas/{id}", $"seija/atlases/relic_outline_atlas/{id}"]);
            foreach (string id in Own<PotionModel>().Select(Name))
                paths.AddRange([$"potions/{id}", $"seija/atlases/potion_atlas/{id}", $"seija/atlases/potion_outline_atlas/{id}"]);
            paths.AddRange(["seija/face_upright", "seija/face_reversed", "seija/face_upright_contrary", "seija/face_reversed_contrary",
                "packed/character_select/char_select_seija", "packed/character_select/char_select_seija_locked", "ui/top_panel/character_icon_seija",
                "ui/top_panel/character_icon_seija_outline", "packed/map/icons/map_marker_seija", "packed/energy_icons/energy_seija",
                "packed/sprite_fonts/seija_energy_icon"]);
            Equal("", string.Join(", ", paths.Where(p => !File.Exists(Path.Combine(s_pck, "images", p + ".png")))), "missing");

            // Chaque ressource du mod citée par une scène existe aussi.
            string Resource(string path) => Path.Combine(s_pck, path["res://".Length..]);
            Equal("", string.Join(", ", Directory.GetFiles(s_pck, "*.t*", SearchOption.AllDirectories).Where(f => f.EndsWith("tscn") || f.EndsWith("tres"))
                .SelectMany(f => ResourcePath().Matches(File.ReadAllText(f)).Select(m => m.Value))
                .Where(p => p.Contains("seija") && !File.Exists(Resource(p)))), "missing in scenes");
            return Task.CompletedTask;
        });

        Test("content: every text formats", () =>
        {
            List<string> problems = [];
            foreach (string language in s_languages)
            {
                SmartFormatter format = Formatter(language);
                void Check(string key, Dictionary<string, object> values)
                {
                    string text = "";
                    try
                    {
                        text = format.Format(s_texts[$"{language}/{key}"], values);
                        string open = Regex.Replace(text, @"\[(\w+)(=[^\]]*)?\]((?:(?!\[/?\1).)*)\[/\1\]", "$3", RegexOptions.Singleline);
                        open = Regex.Replace(open, @"\[(\w+)(=[^\]]*)?\]((?:(?!\[/?\1).)*)\[/\1\]", "$3", RegexOptions.Singleline);
                        if (open.IndexOfAny(['[', ']', '{', '}', '§']) >= 0) problems.Add($"{language}/{key}: {text}");
                    }
                    catch (Exception e)
                    {
                        problems.Add($"{language}/{key}: {e.Message.Split('\n')[0]}");
                    }

                    if (Environment.GetEnvironmentVariable("SHOW_TEXTS") == language)
                    {
                        Console.WriteLine($"{key}: {Regex.Replace(text, @"\[/?\w+(=[^\]]*)?\]", "").Replace("\n", " / ")}");
                    }
                }

                foreach (CardModel canonical in Own<CardModel>())
                {
                    foreach ((bool upgraded, bool inCombat) in new[] { (false, false), (false, true), (true, true) })
                    {
                        CardModel card = new Fight().Give(canonical, upgraded);
                        Dictionary<string, object> values = Values(card.DynamicVars);
                        values["InCombat"] = values["IsTargeting"] = inCombat;
                        Check($"cards/{canonical.Id.Entry}.description", values);
                    }
                }

                foreach (PowerModel power in Own<PowerModel>())
                {
                    Check($"powers/{power.Id.Entry}.description", []);
                    foreach (int amount in new[] { 1, 2 }) Check($"powers/{power.Id.Entry}.smartDescription", new() { ["Amount"] = amount, ["energyPrefix"] = "seija" });
                }

                foreach (RelicModel relic in Own<RelicModel>()) Check($"relics/{relic.Id.Entry}.description", Values(relic.DynamicVars));
                foreach (PotionModel potion in Own<PotionModel>()) Check($"potions/{potion.Id.Entry}.description", Values(potion.DynamicVars));
                foreach (string key in s_texts.Keys.Where(k => k.StartsWith(language) && !Regex.IsMatch(k, "/(cards|powers|relics|potions)/.*escription$")))
                {
                    Check(key[4..], new() { ["Amount"] = 2, ["Cards"] = 3, ["Prerequisite"] = "x" });
                }
            }

            Equal("", string.Join("\n", problems), "problems");
            return Task.CompletedTask;
        });

        Test("mod: it loads, and every patch finds its target", () =>
        {
            typeof(SeijaMod).GetMethod("Initialize", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null);
            Type[] patches = typeof(SeijaMod).Assembly.GetTypes().Where(t => t.GetCustomAttributes<HarmonyPatch>().Any()).ToArray();
            HashSet<Type> applied = Harmony.GetAllPatchedMethods().Select(Harmony.GetPatchInfo)
                .SelectMany(i => i.Prefixes.Concat(i.Postfixes)).Select(p => p.PatchMethod.DeclaringType!).ToHashSet();
            Equal("", string.Join(", ", patches.Where(p => !applied.Contains(p)).Select(p => p.Name)), "patches not applied");
            return Task.CompletedTask;
        });
    }

    private static IEnumerable<string> Keys(string table, AbstractModel model, params string[] suffixes) =>
        suffixes.Select(s => $"{table}/{model.Id.Entry}.{s}");

    private static string Name(AbstractModel model) => model.Id.Entry.ToLowerInvariant();

    private static Dictionary<string, object> Values(DynamicVarSet vars)
    {
        Dictionary<string, object> values = vars.Values.ToDictionary(v => v.Name, v => (object)(v is CalculatedVar c ? c.Calculate(null) : v.BaseValue));
        values["energyPrefix"] = "seija";
        return values;
    }

    /// <summary>La bibliothèque de textes du jeu, avec une imitation de ses trois formats propres.</summary>
    private static SmartFormatter Formatter(string language)
    {
        SmartFormatter format = Smart.CreateDefaultSmartFormat(new SmartSettings
        {
            Formatter = new FormatterSettings { ErrorAction = SmartFormat.Core.Settings.FormatErrorAction.ThrowError },
            Parser = new ParserSettings { ErrorAction = ParseErrorAction.ThrowError },
        });
        format.AddExtensions(new Plain("diff"), new EnergyIcons());
        return format;
    }

    private sealed class EnergyIcons() : Plain("energyIcons");

    private class Plain(string name) : IFormatter
    {
        public string Name { get; set; } = name;
        public bool CanAutoDetect { get; set; }

        public bool TryEvaluateFormat(IFormattingInfo info)
        {
            info.Write(Name == "diff" ? $"{info.CurrentValue:0.#}" : $"<{info.FormatterOptions}{(info.CurrentValue is string ? "" : info.CurrentValue)}E>");
            return true;
        }
    }

    [GeneratedRegex("""res://[^"]+""")]
    private static partial Regex ResourcePath();
}
