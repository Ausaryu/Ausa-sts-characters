using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Settings;

namespace MomijiTest;

/// <summary>Choix faits par les vrais écrans du jeu (sans sélecteur automatique) et fin de tour par l'action du bouton.</summary>
public static class UiTests
{
    private static NPlayerHand Hand => NCombatRoom.Instance!.Ui.Hand;

    public static async Task Run()
    {
        await Bench.StartRun();
        await Bench.Fight();
        using IDisposable real = CardSelectorStack.SuspendTestSelector();
        // Vitesse normale : en « Instant » certaines étapes de l'interface sont sautées.
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Fast;
        await Test("Scout screen, two of three discarded", () => ScoutScreen(2));
        await Test("Scout screen, nothing discarded", () => ScoutScreen(0));
        await Test("Read the Board on the real hand", ReadBoard);
    }

    private static async Task Test(string name, Func<Task> body)
    {
        try
        {
            if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
            {
                await Bench.Fight();
            }
            await Bench.Clear();
            await Bench.Settle();
            Report.TakeErrors();
            await body().WaitAsync(TimeSpan.FromSeconds(60));
        }
        catch (Exception e)
        {
            Report.Check(name, false, "exception " + e);
        }
        List<string> errors = Report.TakeErrors();
        Report.Check($"{name}: no error logged", errors.Count == 0, string.Join(" || ", errors));
    }

    private static async Task ScoutScreen(int picks)
    {
        await MechanicsTests.FillDraw(5);
        Task<IReadOnlyList<CardModel>> scout = ScoutCmd.Scout(Bench.Ctx, Bench.Me, 3);
        await Bench.WaitUntil(() => NOverlayStack.Instance?.Peek() is NSimpleCardSelectScreen, 10, "Scout screen opens");
        await Task.Delay(300);
        NSimpleCardSelectScreen screen = (NSimpleCardSelectScreen)NOverlayStack.Instance!.Peek()!;
        foreach (NGridCardHolder holder in UiHelper.FindAll<NGridCardHolder>(screen).Take(picks).ToList())
        {
            holder.EmitSignal(NCardHolder.SignalName.Pressed, holder);
            await Task.Delay(150);
        }
        NConfirmButton? button = UiHelper.FindAll<NConfirmButton>(screen).FirstOrDefault(b => b.IsEnabled);
        Report.Check("confirm button enabled", button != null);
        await UiHelper.Click(button!);
        Report.Equal("kept", 3 - picks, (await scout.WaitAsync(TimeSpan.FromSeconds(10))).Count);
        Report.Equal("discarded", picks, Bench.Pile(PileType.Discard));
    }

    private static async Task ReadBoard()
    {
        Lance lance = await Bench.Give<Lance>(PileType.Hand);
        Bishop bishop = await Bench.Give<Bishop>(PileType.Hand);
        ReadTheBoard card = await Bench.Give<ReadTheBoard>(PileType.Hand, upgraded: true);
        card.TryManualPlay(null);
        await Bench.WaitUntil(() => Hand.CurrentMode == NPlayerHand.Mode.SimpleSelect, 10, "hand selection opens");
        await Task.Delay(150);
        NHandCardHolder holder = UiHelper.FindAll<NHandCardHolder>(Hand).First(h => h.CardNode?.Model == lance);
        holder.EmitSignal(NCardHolder.SignalName.Pressed, holder);
        await Task.Delay(150);
        NConfirmButton button = Hand.GetNode<NConfirmButton>("%SelectModeConfirmButton");
        if (button.IsEnabled)
        {
            await UiHelper.Click(button);
        }
        await Bench.Settle();
        Report.Check("chosen piece promoted, the other untouched",
            PileType.Hand.GetPile(Bench.Me).Cards.Any(c => c is WhiteHorse) && bishop.Pile?.Type == PileType.Hand);
    }
}
