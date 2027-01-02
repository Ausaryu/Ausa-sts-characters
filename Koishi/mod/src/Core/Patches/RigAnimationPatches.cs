using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace KoishiKomeiji.Core.Patches;

/// <summary>
/// Plays the animations of Koishi's Godot rig (scripts/model_rig.py) where the game only drives Spine ones. The other
/// characters and the monsters are left alone.
/// </summary>
internal static class RigAnimations
{
    internal const string Idle = "idle_loop", LowHealth = "low_health_loop", Relaxed = "relaxed_loop", Die = "die";

    // Same motion under a second name, so that two hits in a row blend instead of snapping back to the first frame.
    private const string Again = "_again";

    private const string RigScene = "res://scenes/koishi/koishi_rig.tscn";

    // By its scene: the rigs of other modded characters, such as Doremy and Momiji, give their nodes the same names.
    internal static AnimationPlayer? PlayerOf(Node? visuals) =>
        visuals?.GetNodeOrNull("Visuals") is { SceneFilePath: RigScene } rig ? rig.GetNode<AnimationPlayer>("AnimationPlayer") : null;

    private static string RestOf(Creature creature) => creature.GetHpPercentRemaining() <= 0.25 ? LowHealth : Idle;

    /// <summary>Plays a loop or a gesture; a gesture is followed by <paramref name="rest"/>.</summary>
    internal static void Play(AnimationPlayer player, string animation, string rest = Idle)
    {
        bool loop = animation is Idle or LowHealth or Relaxed;
        if (loop && player.CurrentAnimation == animation)
        {
            return;
        }

        player.ClearQueue();
        player.Play(player.CurrentAnimation == animation && player.HasAnimation(animation + Again) ? animation + Again : animation);
        player.ClearQueue();
        if (!loop && animation != Die)
        {
            player.Queue(rest);
        }
    }

    /// <summary>Starts a loop anywhere in it, so that two Koishis do not move as one.</summary>
    internal static void PlayAnywhere(AnimationPlayer player, string loop)
    {
        player.Play(loop, customBlend: 0);
        player.Seek(player.CurrentAnimationLength * Random.Shared.NextDouble(), update: true);
    }

    internal static void Trigger(NCreature node, AnimationPlayer player, string trigger)
    {
        string rest = RestOf(node.Entity);
        string? animation = trigger switch
        {
            "Idle" => rest,
            "Relaxed" => Relaxed,
            "Attack" => "attack",
            "Cast" or "PowerUp" => "cast",
            "Hit" => "hurt",
            "Dead" => Die,
            _ => null,
        };
        bool fallen = player.AssignedAnimation == Die && node.Entity.IsDead;
        if (animation != null && !fallen)
        {
            Play(player, animation, rest);
        }
    }

    internal static bool IsPlaying(AnimationPlayer player, string animation) => player.CurrentAnimation == animation || player.CurrentAnimation == animation + Again;
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
internal static class RigTriggerPatch
{
    private static bool Prefix(NCreature __instance, string trigger)
    {
        if (RigAnimations.PlayerOf(__instance.Visuals) is not { } player)
        {
            return true;
        }

        RigAnimations.Trigger(__instance, player, trigger);
        return false;
    }
}

// Whoever joins a combat already hurt or dead takes the matching pose at once.
[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
internal static class RigReadyPatch
{
    private static void Postfix(NCreature __instance)
    {
        if (RigAnimations.PlayerOf(__instance.Visuals) is not { } player)
        {
            return;
        }

        RigAnimations.Trigger(__instance, player, __instance.Entity.IsDead ? "Dead" : "Idle");
        player.Seek(__instance.Entity.IsDead ? player.CurrentAnimationLength : player.CurrentAnimationLength * Random.Shared.NextDouble(), update: true);
    }
}

// Without a Spine animator the game skips the death sound, the form effects' removal and the death animation.
[HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
internal static class RigDeathPatch
{
    private static void Prefix(NCreature __instance, out bool __state)
    {
        __state = __instance.DeathAnimationTask is not { IsCompleted: false };
    }

    private static void Postfix(NCreature __instance, bool __state, ref float __result)
    {
        if (!__state || __instance.Entity.Player is not { } owner || RigAnimations.PlayerOf(__instance.Visuals) is not { } player)
        {
            return;
        }

        SfxCmd.PlayDeath(owner);
        __instance.Visuals.RemoveFormVfx();
        RigAnimations.Play(player, RigAnimations.Die);
        __result = (float)player.CurrentAnimationLength;
    }
}

// Called while the revived character is invisible: no blend from the ground.
[HarmonyPatch(typeof(NCreature), "ImmediatelySetIdle")]
internal static class RigRevivePatch
{
    private static void Postfix(NCreature __instance)
    {
        if (RigAnimations.PlayerOf(__instance.Visuals) is { } player)
        {
            player.Stop();
            RigAnimations.Trigger(__instance, player, "Idle");
            player.Advance(0);
        }
    }
}

[HarmonyPatch(typeof(NCreatureVisuals), nameof(NCreatureVisuals.IsPlayingHurtAnimation))]
internal static class RigIsHurtPatch
{
    private static void Postfix(NCreatureVisuals __instance, ref bool __result)
    {
        if (RigAnimations.PlayerOf(__instance) is { } player)
        {
            __result = RigAnimations.IsPlaying(player, "hurt");
        }
    }
}

[HarmonyPatch(typeof(NCreatureVisuals), nameof(NCreatureVisuals.IsPlayingIdleAnimation))]
internal static class RigIsIdlePatch
{
    private static void Postfix(NCreatureVisuals __instance, ref bool __result)
    {
        if (RigAnimations.PlayerOf(__instance) is { } player)
        {
            __result = player.CurrentAnimation == RigAnimations.Idle || player.CurrentAnimation == RigAnimations.LowHealth;
        }
    }
}

// The shop wraps its first child in a Spine object, which would throw on a Godot rig.
[HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready))]
internal static class RigMerchantReadyPatch
{
    private static bool Prefix(NMerchantCharacter __instance)
    {
        if (RigAnimations.PlayerOf(__instance) is not { } player)
        {
            return true;
        }

        RigAnimations.PlayAnywhere(player, RigAnimations.Relaxed);
        return false;
    }
}

[HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter.PlayAnimation))]
internal static class RigMerchantPlayPatch
{
    private static bool Prefix(NMerchantCharacter __instance, string anim)
    {
        if (RigAnimations.PlayerOf(__instance) is not { } player)
        {
            return true;
        }

        if (player.HasAnimation(anim))
        {
            RigAnimations.Play(player, anim);
        }
        return false;
    }
}

[HarmonyPatch(typeof(NFakeMerchant), "StartCharacterAnimation")]
internal static class RigFakeMerchantPatch
{
    private static void Postfix(NCreatureVisuals visuals)
    {
        if (RigAnimations.PlayerOf(visuals) is { } player)
        {
            RigAnimations.PlayAnywhere(player, RigAnimations.Relaxed);
        }
    }
}

// Outside a combat and a shop, the game over screen creates new visuals and lays them down with Spine.
[HarmonyPatch(typeof(NGameOverScreen), "MoveCreaturesToDifferentLayerAndDisableUi")]
internal static class RigGameOverPatch
{
    private static readonly FieldInfo Container = AccessTools.Field(typeof(NGameOverScreen), "_creatureContainer");

    private static void Prefix(out bool __state)
    {
        __state = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance == null && MegaCrit.Sts2.Core.Nodes.Rooms.NMerchantRoom.Instance == null;
    }

    private static void Postfix(NGameOverScreen __instance, bool __state)
    {
        if (!__state || Container.GetValue(__instance) is not Node container)
        {
            return;
        }

        foreach (Node child in container.GetChildren())
        {
            if (child is NCreatureVisuals && RigAnimations.PlayerOf(child) is { } player)
            {
                RigAnimations.Play(player, RigAnimations.Die);
            }
        }
    }
}
