using HarmonyLib;
using MegaCrit.Sts2.Core.AutoSlay.Scenarios;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace KasenTest;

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

    /// <summary>Clique sur la dernière carte d'un écran de choix : l'animal qui agit.</summary>
    [HarmonyPatch(typeof(NSimpleCardSelectScreen), nameof(NSimpleCardSelectScreen.Create), typeof(IReadOnlyList<CardModel>), typeof(CardSelectorPrefs))]
    private static class ChooseInGrid
    {
        private static void Postfix(NSimpleCardSelectScreen __result, IReadOnlyList<CardModel> cards)
        {
            if (s_active)
            {
                TaskHelper.RunSafely(Click(__result, cards[^1]));
            }
        }

        private static async Task Click(NSimpleCardSelectScreen screen, CardModel card)
        {
            await Task.Delay(500);
            AccessTools.Method(typeof(NSimpleCardSelectScreen), "OnCardClicked").Invoke(screen, [card]);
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
}
