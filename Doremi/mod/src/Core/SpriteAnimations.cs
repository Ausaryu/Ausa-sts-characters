using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Doremi.Core;

/// <summary>
/// Animations de Doremy en combat, jouées par le squelette de doremy_rig.tscn (scripts/model_rig.py).
/// Les patchs ne concernent que Doremy : les autres personnages suivent le chemin normal.
/// </summary>
public static class SpriteAnimations
{
    private static readonly string[] Attacks = ["Attack", "Attack2", "Attack3"];
    private static readonly string[] Casts = ["Cast", "Cast2"];

    private const string PoseMeta = "doremi_pose";

    /// <summary>Le corps affiché de Doremy ; null pour une autre créature.</summary>
    public static Node2D? BodyOf(NCreature creature) =>
        creature.Entity?.Player?.Character is DoremySweet ? creature.Visuals?.Body : null;

    public static AnimationPlayer? PlayerOf(NCreature creature) => BodyOf(creature)?.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");

    /// <summary>Choisit la pose des prochains gestes d'attaque de Doremy ; null pour une pose au hasard.</summary>
    public static void SetPose(Creature doremy, string? pose)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(doremy) is { } node && BodyOf(node) is { } body)
        {
            body.SetMeta(PoseMeta, pose ?? "");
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

    /// <summary>
    /// Joue l'animation du déclencheur. Renvoie false si la créature n'est pas Doremy. Le retour au repos est réglé dans
    /// la scène : seules la chute et la victoire n'y reviennent pas.
    /// </summary>
    private static bool Play(NCreature creature, string trigger)
    {
        if (BodyOf(creature) is not { } body || PlayerOf(creature) is not { } player)
        {
            return false;
        }
        string animation = trigger switch
        {
            // Hasard purement visuel : ne touche pas aux générateurs de la partie.
            "Attack" when body.GetMeta(PoseMeta, "").AsString() is { Length: > 0 } pose => pose,
            "Attack" => Attacks[GD.RandRange(0, Attacks.Length - 1)],
            "Cast" => Casts[GD.RandRange(0, Casts.Length - 1)],
            _ => player.HasAnimation(trigger) ? trigger : "Idle",
        };
        if (player.CurrentAnimation == animation)
        {
            player.Stop(keepState: true);       // rejouer le même geste depuis le début
        }
        player.Play(animation);
        return true;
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
