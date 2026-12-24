using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Momiji.Core;

/// <summary>Choisit l'animation du squelette de Momiji (scripts/model_rig.py) selon le geste demandé par le jeu.</summary>
public static class RigAnimations
{
    private const string LastAttack = "momiji_last_attack", NextCast = "momiji_next_cast";

    private static NCreature? NodeOf(Creature creature) => NCombatRoom.Instance?.GetCreatureNode(creature);

    /// <summary>Le prochain « Cast » lèvera le bouclier (garde) ou fera hurler Momiji (le reste).</summary>
    public static void PrepareCast(CardModel card) => NodeOf(card.Owner.Creature)?.SetMeta(NextCast, card.GainsBlock ? "Cast" : "Howl");

    /// <summary>Lève le bouclier, sans son ni attente.</summary>
    public static void Guard(CardModel card)
    {
        if (card.Type == CardType.Skill && card.Owner.Creature.IsAlive && NodeOf(card.Owner.Creature) is { } node)
        {
            node.SetMeta(NextCast, "Cast");
            node.SetAnimationTrigger("Cast");
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    private static class TriggerPatch
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static void Prefix(NCreature __instance, ref string trigger)
        {
            if (__instance.Entity?.Player?.Character is not MomijiInubashiri)
            {
                return;
            }
            if (trigger == "Attack")
            {
                // Les deux coups alternent : taille descendante, puis remontante.
                trigger = __instance.GetMeta(LastAttack, "Attack2").AsString() == "Attack" ? "Attack2" : "Attack";
                __instance.SetMeta(LastAttack, trigger);
            }
            else if (trigger == "Cast")
            {
                trigger = __instance.GetMeta(NextCast, "Cast").AsString();
                __instance.SetMeta(NextCast, "Cast");
            }
            else if (trigger == "PowerUp")
            {
                trigger = "Howl";
            }
        }
    }
}
