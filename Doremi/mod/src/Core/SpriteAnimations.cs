using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Doremi.Core;

/// <summary>
/// Animations de Doremy en combat, jouées par l'AnimatedSprite2D de doremy_visuals.tscn (images de scripts/sprites.py).
/// Les patchs ne concernent que Doremy : les autres personnages suivent le chemin normal.
/// </summary>
public static class SpriteAnimations
{
    private static readonly string[] Attacks = ["Attack", "Attack2", "Attack3"];
    private static readonly string[] Casts = ["Cast", "Cast2"];

    private const string PoseMeta = "doremi_pose";

    public static AnimatedSprite2D? SpriteOf(NCreature creature) =>
        creature.Entity?.Player?.Character is DoremySweet ? creature.Visuals?.Body as AnimatedSprite2D : null;

    /// <summary>Choisit la pose des prochains gestes d'attaque de Doremy ; null pour une pose au hasard.</summary>
    public static void SetPose(Creature doremy, string? pose)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(doremy) is { } node && SpriteOf(node) is { } sprite)
        {
            sprite.SetMeta(PoseMeta, pose ?? "");
        }
    }

    /// <summary>Joue tout de suite la pose <paramref name="pose"/>, sans son.</summary>
    public static void PlayNow(Creature doremy, string pose)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(doremy) is { } node && doremy.IsAlive)
        {
            Play(node, pose);
        }
    }

    /// <summary>Joue l'animation du déclencheur. Renvoie false si la créature n'est pas Doremy.</summary>
    private static bool Play(NCreature creature, string trigger)
    {
        if (SpriteOf(creature) is not { } sprite)
        {
            return false;
        }
        string animation = trigger switch
        {
            // Hasard purement visuel : ne touche pas aux générateurs de la partie.
            "Attack" when sprite.GetMeta(PoseMeta, "").AsString() is { Length: > 0 } pose => pose,
            "Attack" => Attacks[GD.RandRange(0, Attacks.Length - 1)],
            "Cast" => Casts[GD.RandRange(0, Casts.Length - 1)],
            _ => sprite.SpriteFrames.HasAnimation(trigger) ? trigger : "Idle",
        };
        Callable backToIdle = Callable.From(() => BackToIdle(sprite));
        if (!sprite.HasMeta("doremi_connected"))
        {
            sprite.SetMeta("doremi_connected", true);
            sprite.Connect(AnimatedSprite2D.SignalName.AnimationFinished, backToIdle);
        }
        sprite.Stop();
        sprite.Play(animation);
        return true;
    }

    private static void BackToIdle(AnimatedSprite2D sprite)
    {
        // La chute et la victoire restent sur leur dernière image.
        if (sprite.Animation != "Dead" && sprite.Animation != "Victory")
        {
            sprite.Play("Idle");
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    private static class TriggerPatch
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static bool Prefix(NCreature __instance, string trigger) => !Play(__instance, trigger);
    }

    /// <summary>Entrée en scène au début du combat : elle sort de sa bulle.</summary>
    [HarmonyPatch(typeof(NCombatRoom), "OnCombatSetUp")]
    private static class IntroPatch
    {
        [HarmonyPostfix]
        private static void Postfix(NCombatRoom __instance)
        {
            foreach (NCreature creature in __instance.CreatureNodes)
            {
                if (creature?.Entity is { IsAlive: true })
                {
                    Play(creature, "Start");
                }
            }
        }
    }
}
