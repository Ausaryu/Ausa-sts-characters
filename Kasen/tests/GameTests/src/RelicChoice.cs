using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens;

namespace KasenTest;

/// <summary>
/// Répond à l'écran de choix d'une relique par un clic, comme un joueur. La partie automatique du jeu n'y répond que chez Neow :
/// ailleurs, elle ne s'attend à aucun écran sur la carte.
/// </summary>
[HarmonyPatch(typeof(NChooseARelicSelection), nameof(NChooseARelicSelection.ShowScreen))]
public static class RelicChoice
{
    /// <summary>La place de la relique prise parmi celles offertes, ou -1 pour passer.</summary>
    public static Func<IReadOnlyList<RelicModel>, int> Next = _ => 0;

    /// <summary>Appelé pendant que l'écran est ouvert.</summary>
    public static Func<Task> WhileOpen = () => Task.CompletedTask;

    public static List<List<RelicModel>> Offers { get; } = [];

    private static void Postfix(NChooseARelicSelection? __result, IReadOnlyList<RelicModel> relics)
    {
        if (__result is null || (AutoSlayTests.Active && RunManager.Instance.DebugOnlyGetState()!.CurrentActIndex == 0))
        {
            return;
        }

        Offers.Add([.. relics]);
        TaskHelper.RunSafely(Answer(__result, Next(relics)));
    }

    private static async Task Answer(NChooseARelicSelection screen, int index)
    {
        await Task.Delay(400);
        await WhileOpen();
        if (!Godot.GodotObject.IsInstanceValid(screen) || !screen.IsInsideTree())
        {
            return;
        }

        if (index < 0)
        {
            AccessTools.Method(typeof(NChooseARelicSelection), "OnSkipButtonReleased").Invoke(screen, [null]);
            return;
        }

        NRelicBasicHolder holder = screen.GetNode("RelicRow").GetChildren().OfType<NRelicBasicHolder>().ElementAt(index);
        AccessTools.Method(typeof(NChooseARelicSelection), "SelectHolder").Invoke(screen, [holder]);
    }
}
