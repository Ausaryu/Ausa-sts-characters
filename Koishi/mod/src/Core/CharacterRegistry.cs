using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Models;

namespace KoishiKomeiji.Core;

/// <summary>One playable character registered by a mod.</summary>
/// <param name="OwnerModId">Id of the mod that registered it.</param>
/// <param name="CharacterType">The character class, a subclass of <see cref="CharacterModel"/>.</param>
public sealed record RegisteredCharacter(string OwnerModId, Type CharacterType);

/// <summary>
/// Adds playable characters to the game. The game lists its characters in <c>ModelDb.AllCharacters</c>; the core
/// appends the registered ones after them, so they show up on the character select screen, and their card, relic
/// and potion pools join the game pools.
/// Modded characters are always unlocked: the game only locks its own characters behind epochs.
/// Call it from your mod initializer, before the game builds its model database.
/// </summary>
public static class CharacterRegistry
{
    private static readonly List<RegisteredCharacter> s_registered = new List<RegisteredCharacter>();

    /// <summary>Everything registered so far, in registration order (the order of the select screen).</summary>
    public static IReadOnlyList<RegisteredCharacter> Registered => s_registered;

    // How a type becomes its canonical model. The game database needs the engine: the smoke test swaps it out.
    internal static Func<Type, CharacterModel> Resolve { get; set; } =
        type => ModelDb.GetById<CharacterModel>(ModelDb.GetId(type));

    /// <summary>Adds the playable character <typeparamref name="TCharacter"/>.</summary>
    /// <param name="ownerModId">Id of the calling mod, used in logs.</param>
    /// <exception cref="InvalidOperationException">The character is already registered.</exception>
    public static void Add<TCharacter>(string ownerModId)
        where TCharacter : CharacterModel
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerModId);
        Type type = typeof(TCharacter);
        if (s_registered.Any(c => c.CharacterType == type))
        {
            throw new InvalidOperationException($"{type.Name} is already registered.");
        }

        s_registered.Add(new RegisteredCharacter(ownerModId, type));
        KoishiMod.Logger.Info($"{ownerModId} added character {type.Name}.");
    }

    /// <summary>The game characters followed by the registered ones, without duplicates.</summary>
    internal static IEnumerable<CharacterModel> AppendTo(IEnumerable<CharacterModel> gameCharacters)
    {
        if (s_registered.Count == 0)
        {
            return gameCharacters;
        }

        List<CharacterModel> all = gameCharacters.ToList();
        foreach (RegisteredCharacter registered in s_registered)
        {
            CharacterModel model = Resolve(registered.CharacterType);
            if (!all.Contains(model))
            {
                all.Add(model);
            }
        }

        return all;
    }

    internal static void ClearForTests() => s_registered.Clear();
}
