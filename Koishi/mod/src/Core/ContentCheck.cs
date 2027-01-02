using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace KoishiKomeiji.Core;

/// <summary>
/// Startup check of the registered characters, in the running game: their resources load and their texts exist.
/// Writes one summary line per character in the game log, plus one line per problem, for example
/// <c>[Koishi] Koishi/KOISHI: 42 checks, 0 problems.</c>
/// </summary>
internal static class ContentCheck
{
    internal static void Run()
    {
        foreach (RegisteredCharacter registered in CharacterRegistry.Registered)
        {
            try
            {
                Check(registered);
            }
            catch (Exception ex)
            {
                KoishiMod.Logger.Error($"{registered.OwnerModId}/{registered.CharacterType.Name}: check failed: {ex}");
            }
        }
    }

    private static void Check(RegisteredCharacter registered)
    {
        CharacterModel character = CharacterRegistry.Resolve(registered.CharacterType);
        string label = $"{registered.OwnerModId}/{character.Id.Entry}";
        List<string> problems = new List<string>();
        int checks = 0;

        void Expect(bool ok, string problem)
        {
            checks++;
            if (!ok)
            {
                problems.Add(problem);
            }
        }

        void ExpectLoads(string what, Func<object?> load)
        {
            object? resource = null;
            try
            {
                resource = load();
            }
            catch (Exception ex)
            {
                problems.Add($"{what}: {ex.GetBaseException().Message}");
                checks++;
                return;
            }

            Expect(resource is not null, $"{what} does not load");
        }

        foreach (string path in character.AssetPathsCharacterSelect.Concat(character.AssetPaths).Distinct())
        {
            Expect(ResourceLoader.Exists(path), $"missing resource {path}");
        }

        ExpectLoads("character select icon", () => character.CharacterSelectIcon);
        ExpectLoads("top panel icon", () => character.IconTexture);
        ExpectLoads("map marker", () => character.MapMarker);
        Expect(ResourceLoader.Exists(character.CardPool.EnergyIconPath), $"missing energy icon {character.CardPool.EnergyIconPath}");
        Expect(LocString.Exists("characters", character.Id.Entry + ".title"), $"no text characters/{character.Id.Entry}.title");
        Expect(LocString.Exists("characters", character.Id.Entry + ".description"), $"no text characters/{character.Id.Entry}.description");

        foreach (CardModel card in character.CardPool.AllCards.Concat(character.StartingDeck).Distinct())
        {
            ExpectLoads($"portrait of {card.Id.Entry}", () => card.Portrait);

            Expect(LocString.Exists("cards", card.Id.Entry + ".title"), $"no text cards/{card.Id.Entry}.title");
            Expect(LocString.Exists("cards", card.Id.Entry + ".description"), $"no text cards/{card.Id.Entry}.description");
        }

        foreach (RelicModel relic in character.RelicPool.AllRelics.Concat(character.StartingRelics).Distinct())
        {
            ExpectLoads($"icon of {relic.Id.Entry}", () => relic.Icon);
            ExpectLoads($"outline of {relic.Id.Entry}", () => relic.IconOutline);
            ExpectLoads($"big icon of {relic.Id.Entry}", () => relic.BigIcon);
            Expect(LocString.Exists("relics", relic.Id.Entry + ".title"), $"no text relics/{relic.Id.Entry}.title");
            Expect(LocString.Exists("relics", relic.Id.Entry + ".description"), $"no text relics/{relic.Id.Entry}.description");
        }

        foreach (PotionModel potion in character.PotionPool.AllPotions)
        {
            ExpectLoads($"image of {potion.Id.Entry}", () => potion.Image);
            ExpectLoads($"outline of {potion.Id.Entry}", () => potion.Outline);
            Expect(ResourceLoader.Exists(potion.LargeImagePath), $"missing resource {potion.LargeImagePath}");
            Expect(LocString.Exists("potions", potion.Id.Entry + ".title"), $"no text potions/{potion.Id.Entry}.title");
            Expect(LocString.Exists("potions", potion.Id.Entry + ".description"), $"no text potions/{potion.Id.Entry}.description");
        }

        // Powers have no pool: check those defined in the character's assembly.
        Assembly assembly = registered.CharacterType.Assembly;
        foreach (PowerModel power in ModelDb.AllPowers.Where(p => p.GetType().Assembly == assembly))
        {
            ExpectLoads($"icon of {power.Id.Entry}", () => power.Icon);
            // Not by the id: the game names a temporary Strength after the card which gives it.
            foreach (LocString text in new[] { power.Title, power.Description })
            {
                Expect(LocString.Exists(text.LocTable, text.LocEntryKey), $"no text {text.LocTable}/{text.LocEntryKey}");
            }
        }

        foreach (string problem in problems)
        {
            KoishiMod.Logger.Warn($"{label}: {problem}");
        }

        string summary = $"{label}: {checks} checks, {problems.Count} problems.";
        if (problems.Count == 0)
        {
            KoishiMod.Logger.Info(summary);
        }
        else
        {
            KoishiMod.Logger.Warn(summary);
        }
    }
}
