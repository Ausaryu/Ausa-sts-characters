using HarmonyLib;
using MegaCrit.Sts2.Core.AutoSlay.Scenarios;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KoishiTest;

/// <summary>Un des deux joueurs d'un scénario du jeu. Les options --scenario et --mp-* viennent du lanceur, le verdict du journal.</summary>
public static class MultiplayerTests
{
    private static bool s_active;

    public static void Start()
    {
        s_active = true;
        MultiplayerScenarioRunner.StartFromCommandLine();
    }

    /// <summary>Le jeu a déjà ouvert le menu principal : le refaire est une erreur pour lui.</summary>
    [HarmonyPatch(typeof(MultiplayerScenarioRunner), "LaunchMainMenuAsync")]
    private static class MenuAlreadyOpen
    {
        private static bool Prefix(ref Task __result)
        {
            __result = Task.CompletedTask;
            return false;
        }
    }

    /// <summary>Sans carte son, la musique ne se charge pas. Toute autre erreur du jeu fait échouer le scénario.</summary>
    [HarmonyPatch("MegaCrit.Sts2.Core.AutoSlay.Scenarios.ErrorLogMonitor", "SummaryIfGameError")]
    private static class NoMusicHere
    {
        private static void Postfix(ref string? __result)
        {
            if (__result?.StartsWith("Act music bank failed to load") == true)
            {
                __result = null;
            }
        }
    }

    /// <summary>Répond à la place de la souris. Le jeu envoie ensuite le choix à l'autre joueur, comme d'habitude.</summary>
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.SelectCards))]
    private static class ChooseInHand
    {
        private static bool Prefix(CardSelectorPrefs prefs, Func<CardModel, bool>? filter, ref Task<IEnumerable<CardModel>> __result)
        {
            if (!s_active)
            {
                return true;
            }
            Player me = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState())!;
            __result = Choose(PileType.Hand.GetPile(me).Cards.Where(filter ?? (_ => true)).Reverse().Take(prefs.MaxSelect).ToList());
            return false;
        }

        /// <summary>Le jeu renumérote l'action après un choix : le scénario doit avoir eu le temps d'en noter le premier numéro.</summary>
        private static async Task<IEnumerable<CardModel>> Choose(List<CardModel> cards)
        {
            await Task.Delay(500);
            return cards;
        }
    }

    /// <summary>Chaque déplacement se fait sur les deux machines. Leurs mains sont ensuite comparées, ordre compris, par « expect in-sync ».</summary>
    [HarmonyPatch(typeof(HandOrder), nameof(HandOrder.Move))]
    private static class MovedCard
    {
        private static void Postfix(CardModel card, int index)
        {
            if (!s_active)
            {
                return;
            }
            Log.Info($"[KoishiTest] {card.Owner.NetId} moved {card.Id.Entry} to {index}");
            if (PileType.Hand.GetPile(card.Owner).Cards[index] != card)
            {
                Log.Error($"[KoishiTest] {card.Id.Entry} is not at {index}");
            }
        }
    }

    /// <summary>Les cartes Inconscientes visent l'ennemi que leur joueur a visé, pas celui de l'autre. Une erreur fait échouer le scénario.</summary>
    [HarmonyPatch(typeof(MegaCrit.Sts2.Core.Combat.History.CombatHistory), nameof(MegaCrit.Sts2.Core.Combat.History.CombatHistory.CardPlayStarted))]
    private static class OwnTarget
    {
        private static readonly Dictionary<ulong, Creature> s_aimed = [];

        private static void Postfix(CardPlay cardPlay)
        {
            if (!s_active || cardPlay.Target is not { Side: CombatSide.Enemy } target)
            {
                return;
            }
            ulong player = cardPlay.Player.NetId;
            if (!cardPlay.IsAutoPlay)
            {
                s_aimed[player] = target;
            }
            else if (cardPlay.Card is UnconsciousCard)
            {
                // Hors de tout combat : une cible visée au combat d'avant, et celle qu'un rejeu trouve déjà morte.
                bool chosen = s_aimed.TryGetValue(player, out Creature? aimed) && aimed.IsAlive && aimed.CombatState is { } combat && combat == target.CombatState;
                Log.Info($"[KoishiTest] {player} {cardPlay.Card.Id.Entry} on {target.SlotName}, {(chosen ? "chosen" : "leftmost")}");
                if (chosen && aimed != target)
                {
                    Log.Error($"[KoishiTest] {player} aimed at {aimed!.SlotName}");
                }
            }
        }
    }
}
