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

namespace DoremiTest;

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
        await Test("Reverie, one card chosen", () => Reverie(1));
        await Test("Reverie, nothing chosen", () => Reverie(0));
        await Test("Reverie, end turn pressed again while choosing", () => Reverie(1, pressAgain: true));
        await Test("Reverie, three turns in a row", ReverieRepeated);
        await Test("Devour on the real screen: 2 of 3", () => Devour(2));
        await Test("Devour on the real screen: 1 of 3", () => Devour(1));
        await Test("Devour on the real screen: none", () => Devour(0));
        await Test("Dream from hand on the real screen", DreamFromHand);
        await Test("Lucidity on the real screen", Lucidity);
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

    private static void PressEndTurn() =>
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new EndPlayerTurnAction(Bench.Me, Bench.Me.PlayerCombatState!.TurnNumber));

    private static async Task PickInHand(params CardModel[] cards)
    {
        await Bench.WaitUntil(() => Hand.CurrentMode == NPlayerHand.Mode.SimpleSelect, 10, "hand selection opens");
        await Task.Delay(150);
        foreach (CardModel card in cards)
        {
            NHandCardHolder holder = UiHelper.FindAll<NHandCardHolder>(Hand).First(h => h.CardNode?.Model == card);
            holder.EmitSignal(NCardHolder.SignalName.Pressed, holder);
            await Task.Delay(150);
        }
    }

    private static async Task Confirm(string what)
    {
        NConfirmButton button = Hand.GetNode<NConfirmButton>("%SelectModeConfirmButton");
        Report.Check($"{what}: confirm button enabled", button.IsEnabled);
        await UiHelper.Click(button);
    }

    private static async Task Reverie(int picks, bool pressAgain = false)
    {
        for (int i = 0; i < 10; i++)
        {
            await Bench.Give<DefendDoremi>(PileType.Draw);
        }
        await Bench.Power<ReveriePower>(Bench.Doremy, 1);
        CardModel ram = await Bench.Give<RamCharge>(PileType.Hand);
        CardModel strike = await Bench.Give<StrikeDoremi>(PileType.Hand);
        await Turn(picks == 0 ? [] : [ram], pressAgain, strike);
        Report.Equal("discarded or dreamed as chosen", picks == 0 ? PileType.Discard : PileType.Hand, ram.Pile?.Type ?? PileType.None);
        Report.Equal("the other card is discarded", PileType.Discard, strike.Pile?.Type ?? PileType.None);
        Report.Equal("new hand", 5 + picks, Bench.Pile(PileType.Hand));
        Report.Equal("hand UI matches the hand", Bench.Pile(PileType.Hand), UiHelper.FindAll<NHandCardHolder>(Hand).Count(h => h.CardNode != null));
    }

    private static async Task ReverieRepeated()
    {
        for (int i = 0; i < 25; i++)
        {
            await Bench.Give<DefendDoremi>(PileType.Draw);
        }
        await Bench.Power<ReveriePower>(Bench.Doremy, 1);
        for (int turn = 0; turn < 3; turn++)
        {
            await Bench.Give<StrikeDoremi>(PileType.Hand);
            await Turn([PileType.Hand.GetPile(Bench.Me).Cards[0]], pressAgain: false, null);
        }
        CardModel card = PileType.Hand.GetPile(Bench.Me).Cards.First(c => c is DefendDoremi);
        Report.Check("cards are playable after it", await Bench.Play(card));
    }

    private static async Task Turn(CardModel[] picks, bool pressAgain, CardModel? probe)
    {
        int turn = Bench.Me.PlayerCombatState!.TurnNumber;
        int hp = Bench.Enemies.Count;
        PressEndTurn();
        await PickInHand(picks);
        Report.Info($"while choosing: ready to end turn = {CombatManager.Instance.IsPlayerReadyToEndTurn(Bench.Me)}, actions disabled = {CombatManager.Instance.PlayerActionsDisabled}, end turn button enabled = {NCombatRoom.Instance!.Ui.EndTurnButton.IsEnabled}, phase = {Bench.Me.PlayerCombatState.Phase}, card playable = {probe?.CanPlay()}");
        if (pressAgain)
        {
            PressEndTurn();
            await Task.Delay(300);
        }
        await Confirm("Reverie");
        bool sawEnemy = false, playable = false, button = false;
        await Bench.WaitUntil(() =>
        {
            if (Bench.Doremy.CombatState?.CurrentSide == CombatSide.Enemy)
            {
                sawEnemy = true;
                playable |= PileType.Hand.GetPile(Bench.Me).Cards.Any(c => c.CanPlay());
                button |= NCombatRoom.Instance!.Ui.EndTurnButton.IsEnabled;
            }
            return Bench.Me.PlayerCombatState!.TurnNumber > turn && Bench.Me.PlayerCombatState.Phase == PlayerTurnPhase.Play;
        }, 25, "turn ends after Reverie's choice");
        await Bench.Settle();
        Report.Equal("exactly one turn passed", turn + 1, Bench.Me.PlayerCombatState.TurnNumber);
        Report.Check("the enemy turn took place", sawEnemy);
        Report.Check("nothing playable and no end turn button during the enemy turn", !playable && !button, $"card playable {playable}, button {button}");
        Report.Check("player can act again", !CombatManager.Instance.PlayerActionsDisabled && NCombatRoom.Instance!.Ui.EndTurnButton.IsEnabled);
    }

    private static async Task<NCombatPileCardSelectScreen> PileScreen()
    {
        await Bench.WaitUntil(() => NOverlayStack.Instance?.Peek() is NCombatPileCardSelectScreen, 10, "pile selection opens");
        await Task.Delay(200);
        return (NCombatPileCardSelectScreen)NOverlayStack.Instance!.Peek()!;
    }

    private static async Task Click(NCombatPileCardSelectScreen screen, int count)
    {
        NCardGrid grid = UiHelper.FindFirst<NCardGrid>(screen)!;
        foreach (NGridCardHolder holder in UiHelper.FindAll<NGridCardHolder>(screen).Take(count).ToList())
        {
            grid.EmitSignal(NCardGrid.SignalName.HolderPressed, holder);
            await Task.Delay(100);
        }
    }

    private static async Task Devour(int picks)
    {
        for (int i = 0; i < 3; i++)
        {
            await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        }
        CardModel card = await Bench.Give<MidnightSnack>(PileType.Hand);
        Report.Check("card accepted", card.TryManualPlay(null));
        NCombatPileCardSelectScreen screen = await PileScreen();
        Report.Equal("3 cards shown", 3, UiHelper.FindAll<NGridCardHolder>(screen).Count);
        await Click(screen, picks);
        if (Godot.GodotObject.IsInstanceValid(screen) && screen.IsInsideTree())
        {
            NConfirmButton confirm = screen.GetNode<NConfirmButton>("%Confirm");
            Report.Check($"confirm enabled with {picks} chosen", confirm.IsEnabled);
            await UiHelper.Click(confirm);
        }
        await Bench.Settle();
        Report.Equal("Devoured", picks, Bench.Pile(PileType.Exhaust));
        Report.Equal("Block", 6 + 3 * picks, Bench.Doremy.Block);
    }

    private static async Task DreamFromHand()
    {
        CardModel keep = await Bench.Give<DefendDoremi>(PileType.Hand);
        CardModel dream = await Bench.Give<StrikeDoremi>(PileType.Hand);
        CardModel nap = await Bench.Give<Nap>(PileType.Hand);
        nap.TryManualPlay(null);
        await PickInHand(dream);
        if (Hand.CurrentMode == NPlayerHand.Mode.SimpleSelect)
        {
            await Confirm("Nap");
        }
        await Bench.Settle();
        Report.Check("chosen card dreamed, other kept", dream.Pile?.Type == DreamPile.Dream && keep.Pile?.Type == PileType.Hand);
        await Task.Delay(500);
        Report.Equal("hand UI matches the hand", 1, UiHelper.FindAll<NHandCardHolder>(Hand).Count(h => h.CardNode != null));
    }

    private static async Task Lucidity()
    {
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Give<NightmareUnleashed>(DreamPile.Dream);
        (await Bench.Give<Lucidity>(PileType.Hand)).TryManualPlay(null);
        await Click(await PileScreen(), 1);
        await Bench.Settle();
        Report.Equal("one card awakened", 1, Bench.Pile(PileType.Hand));
        Report.Equal("it is free", 0, PileType.Hand.GetPile(Bench.Me).Cards[0].EnergyCost.GetAmountToSpend());
    }
}
