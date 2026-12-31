using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Rooms;
using SeijaKijin.Rules;

namespace SeijaKijin.Visuals;

/// <summary>
/// Plays Seija's own model (scenes/seija/seija_rig.tscn, written by tools/model_rig.py). The game only drives Spine models:
/// for hers, these patches forward its triggers to two players, one for the gestures and one that turns her upside down.
/// Every gesture works in both senses. Nothing here touches the state of the fight.
/// </summary>
internal static class SeijaModel
{
    private const float DeathLength = 2.4f;
    private static readonly string[] s_attacks = ["Attack", "Attack2"];
    private static readonly StringName s_reversed = "seija_reversed";
    private static readonly Vector2 s_talkUpright = new(40, -275);
    private static readonly Vector2 s_talkReversed = new(40, -75);

    private static bool IsSeija(NCreature node) => node.Entity?.Player?.Character is Seija && GodotObject.IsInstanceValid(node.Visuals);

    private static AnimationPlayer? Gestures(Node? body) => body?.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");

    private static AnimationPlayer? Turns(Node? body) => body?.GetNodeOrNull<AnimationPlayer>("SensPlayer");

    private static void Play(Node? body, string gesture)
    {
        if (Gestures(body) is not { } player || !player.HasAnimation(gesture))
        {
            return;
        }

        if (player.CurrentAnimation == gesture)
        {
            player.Stop(keepState: true); // The same gesture again starts over.
        }

        player.Play(gesture);
    }

    /// <summary>Somersaults if the model does not show this sense yet.</summary>
    private static void Turn(NCreature node, bool reversed, bool withGesture)
    {
        Node2D body = node.Visuals.Body;
        if (Turns(body) is not { } player || body.GetMeta(s_reversed, false).AsBool() == reversed)
        {
            return;
        }

        body.SetMeta(s_reversed, reversed);
        player.Play(reversed ? "VersEnvers" : "VersEndroit");
        if (node.Visuals.TalkPosition is { } talk)
        {
            talk.Position = reversed ? s_talkReversed : s_talkUpright;
        }

        // An attack or a spell under way goes on while she turns.
        if (withGesture && Gestures(body)?.CurrentAnimation.ToString() is null or "" or "Idle" or "Guard")
        {
            Play(body, "Flip");
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    private static class Triggers
    {
        private static void Postfix(NCreature __instance, string trigger)
        {
            if (!IsSeija(__instance))
            {
                return;
            }

            Play(__instance.Visuals.Body, trigger switch
            {
                // Purely visual: does not draw from the generators of the run.
                "Attack" => s_attacks[GD.RandRange(0, s_attacks.Length - 1)],
                "PowerUp" => "Cast",
                "Relaxed" => "Idle",
                _ => trigger,
            });
        }
    }

    [HarmonyPatch(typeof(Sense), nameof(Sense.RefreshHand))]
    private static class SenseChanged
    {
        private static void Postfix(Player player)
        {
            if (NCombatRoom.Instance?.GetCreatureNode(player.Creature) is { } node && IsSeija(node) && player.Creature.IsAlive)
            {
                Turn(node, Sense.IsReversed(player), withGesture: true);
            }
        }
    }

    [HarmonyPatch(typeof(Creature), nameof(Creature.GainBlockInternal))]
    private static class Block
    {
        private static void Postfix(Creature __instance)
        {
            if (__instance.Player?.Character is Seija && NCombatRoom.Instance?.GetCreatureNode(__instance) is { } node && IsSeija(node)
                && Gestures(node.Visuals.Body)?.CurrentAnimation.ToString() == "Idle")
            {
                Play(node.Visuals.Body, "Guard");
            }
        }
    }

    /// <summary>Without a Spine model the game skips the death gesture, its sound and the time it takes.</summary>
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static class Death
    {
        private static void Prefix(NCreature __instance, out bool __state) =>
            __state = IsSeija(__instance) && __instance.DeathAnimationTask is not { IsCompleted: false };

        private static void Postfix(NCreature __instance, bool __state, ref float __result)
        {
            if (!__state)
            {
                return;
            }

            SfxCmd.PlayDeath(__instance.Entity.Player!);
            __instance.Visuals.RemoveFormVfx();
            Turn(__instance, reversed: false, withGesture: false); // She falls to the ground, whatever her sense.
            Play(__instance.Visuals.Body, "Dead");
            __result = Math.Max(__result, DeathLength);
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartReviveAnim))]
    private static class Revival
    {
        private static void Postfix(NCreature __instance)
        {
            if (IsSeija(__instance))
            {
                Play(__instance.Visuals.Body, "Idle");
                Turn(__instance, Sense.IsReversed(__instance.Entity.Player!), withGesture: false);
            }
        }
    }

    /// <summary>The last enemy fell: she gloats.</summary>
    [HarmonyPatch(typeof(NCombatRoom), "RestrictControllerNavigation", typeof(CombatRoom))]
    private static class Win
    {
        private static void Postfix(NCombatRoom __instance)
        {
            foreach (NCreature node in __instance.CreatureNodes.Where(n => IsSeija(n) && n.Entity.IsAlive))
            {
                Play(node.Visuals.Body, "Victory");
            }
        }
    }

    /// <summary>The shop plays Spine animations on its first child. "die" is asked when the run is abandoned there.</summary>
    [HarmonyPatch(typeof(NMerchantCharacter))]
    private static class Shop
    {
        private static Node? ModelOf(NMerchantCharacter character) => character.GetNodeOrNull("Visuals") is { } body && Turns(body) != null ? body : null;

        [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter._Ready))]
        private static bool Ready(NMerchantCharacter __instance) => ModelOf(__instance) is null;

        [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter.PlayAnimation))]
        private static bool PlayAnimation(NMerchantCharacter __instance, string anim)
        {
            if (ModelOf(__instance) is not { } body)
            {
                return true;
            }

            Play(body, anim == "die" ? "Dead" : "Idle");
            return false;
        }
    }

    /// <summary>In a multiplayer campfire half of the characters face the other way.</summary>
    [HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter.FlipX))]
    private static class Campfire
    {
        private static void Postfix(NRestSiteCharacter __instance)
        {
            if (__instance.GetNodeOrNull<Node2D>("Visuals") is { } body && Turns(body) != null)
            {
                body.Scale *= new Vector2(-1, 1);
                body.Position *= new Vector2(-1, 1);
            }
        }
    }
}
