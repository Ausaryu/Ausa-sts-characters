using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using Godot;
using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Settings;

namespace KasenTest;

/// <summary>Écran de sélection, choix du début d'acte, cartes en main, marchand, feu de camp et fin de partie. Avec SHOTS=1, des captures à relire.</summary>
public static class VisualTests
{
    public static async Task Run()
    {
        await Step("character select", CharacterSelect);
        RelicChoice.WhileOpen = async () =>
        {
            await Task.Delay(1200);
            await Shot("act_choice");
        };
        await Bench.StartRun();
        RelicChoice.WhileOpen = () => Task.CompletedTask;
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        await Step("own assets", OwnAssets);
        await Step("fight left with the drawn hand", Bench.Fight);
        await Step("shop", () => Room(RoomType.Shop, MapPointType.Shop, "shop"));
        await Step("rest site", () => Room(RoomType.RestSite, MapPointType.RestSite, "rest_site"));
        // En dernier : Bench.Clear retire des cartes affichées, et le jeu s'en plaint quand on quitte ensuite ce combat (vu aussi avec des Frappes).
        await Step("combat", Combat);
        await Step("pack", FullPack);
    }

    private static async Task CharacterSelect()
    {
        NMainMenu menu = NGame.Instance!.MainMenu!;
        NCharacterSelectScreen screen = menu.SubmenuStack.GetSubmenuType<NCharacterSelectScreen>();
        screen.InitializeSingleplayer();
        menu.SubmenuStack.Push(screen);
        await Task.Delay(500);
        NCharacterSelectButton button = UiHelper.FindAll<NCharacterSelectButton>(screen).First(b => b.Character is KasenCharacter);
        button.UnlockIfPossible();
        Report.Check("Kasen is selectable", !button.IsLocked);
        button.Select();
        await Task.Delay(1500);
        await Shot("select");
    }

    private static Task OwnAssets()
    {
        KasenCharacter c = ModelDb.Character<KasenCharacter>();
        List<string> missing = c.AssetPaths.Concat(c.AssetPathsCharacterSelect).Append(c.CardPool.EnergyIconPath).Distinct().Where(p => !ResourceLoader.Exists(p)).ToList();
        Report.Check("character assets exist", missing.Count == 0, string.Join(", ", missing));
        return Task.CompletedTask;
    }

    private static async Task Combat()
    {
        await Bench.Fight();
        await Bench.Clear();
        await Bench.Bonds(ModelDb.Relic<KasenTiger>(), ModelDb.Relic<KasenEagle>(), ModelDb.Relic<KasenRaiju>());
        await Arm.Hold(Bench.Ctx, Bench.Me, Bench.Enemies[0], 4, null);
        await Bench.Give<KasenHeel>(PileType.Hand);
        await Bench.Give<KasenFingerMarks>(PileType.Hand);
        await Bench.Give<KasenVowPatience>(PileType.Hand);
        await Bench.Give<KasenKingOfBeasts>(PileType.Hand);
        await Bench.Settle();
        await Task.Delay(800);
        Report.Equal("cards shown in hand", 4, UiHelper.FindAll<NCard>(NCombatRoom.Instance!.Ui.Hand).Count(c => c.Model != null));
        await Shot("combat");
    }

    /// <summary>Quatre animaux dont un fatigué et un au niveau 3, une proie et un Vœu, puis ce qui bouge : actions, bras et Écart.</summary>
    private static async Task FullPack()
    {
        await Bench.Clear();
        await Bench.Bonds(ModelDb.Relic<KasenTiger>(), ModelDb.Relic<KasenEagle>(), ModelDb.Relic<KasenRaiju>(), ModelDb.Relic<KasenYoungDragon>());
        List<KasenAnimal> pack = Pack.Of(Bench.Me).ToList();
        pack[1].IsTired = true;
        pack[2].KasenLevel = KasenBond.MaxLevel;
        Creature small = Bench.Enemies[1], large = Bench.Enemies[0];
        await Arm.Hold(Bench.Ctx, Bench.Me, large, 2, null);
        await Vows.Take<KasenVowPatiencePower>(Bench.Ctx, Bench.Me, 1, await Bench.Give<KasenVowPatience>(PileType.Hand));
        await Frames("pack", 900);
        Report.Equal("animals shown", 4, Shown("KasenFight").Count(node => node is not Sprite2D));
        Report.Check("vow badge shown", Shown("KasenFight").OfType<Sprite2D>().Any());

        await Arm.Tighten(Bench.Ctx, Bench.Me, 3, null);
        await Frames("grip_2", 500);
        Task move = Arm.Hold(Bench.Ctx, Bench.Me, small, 1, null);
        while (Arm.HoldOf(Bench.Me)?.Owner != small)
        {
            await Task.Delay(10);
        }

        await Frames("arm_flying", 60);
        await move;
        await Arm.Tighten(Bench.Ctx, Bench.Me, Arm.MaxGrip, null);
        await Frames("grip_3", 700);

        Task order = Pack.OrderAll(Bench.Ctx, Bench.Me, null);
        await Frames("acting", 130);
        await order;
        await Vows.Break(Bench.Ctx, Bench.Me);
        await Frames("lapse", 250);
        await Frames("all_tired", 1200);
        await CreatureCmd.Kill(small);
        await Frames("returning", 120);
        await Task.Delay(1500);
        await Shot("after_death");
        Report.Check("the arm is back", Arm.HoldOf(Bench.Me) is null);


        static async Task Frames(string name, int wait)
        {
            await Task.Delay(wait);
            await Shot(name);
        }

        static IEnumerable<Node2D> Shown(string name) =>
            NCombatRoom.Instance!.GetCreatureNode(Bench.Hero)!.Visuals.GetNode(name).GetChildren().OfType<Node2D>().Where(node => node.Visible);
    }

    private static async Task Room(RoomType type, MapPointType point, string name)
    {
        await RunManager.Instance.EnterRoomDebug(type, point, showTransition: false).WaitAsync(TimeSpan.FromSeconds(20));
        await Task.Delay(1200);
        await Shot(name);
    }

    /// <summary>Capture à côté du fichier de résultats, seulement avec un vrai rendu (SHOTS=1).</summary>
    private static async Task Shot(string name)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }
        await NGame.Instance!.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string folder = Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("KASEN_TEST_OUT"))!;
        NGame.Instance.GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder, name + ".png"));
    }

    public static async Task Ending()
    {
        await Bench.StartRun();
        await Step("the Architect's room leads to the victory screen", async () =>
        {
            await RunManager.Instance.EnterRoomDebug(RoomType.Event, MapPointType.Unknown, ModelDb.Event<MegaCrit.Sts2.Core.Models.Events.TheArchitect>(), showTransition: false).WaitAsync(TimeSpan.FromSeconds(20));
            for (int i = 0; i < 30 && NOverlayStack.Instance?.Peek() is not NGameOverScreen; i++)
            {
                await Task.Delay(700);
                NEventOptionButton? option = UiHelper.FindAll<NEventOptionButton>(NRun.Instance!).FirstOrDefault(b => !b.Option.IsLocked);
                if (option != null)
                {
                    Report.Info($"option \"{option.Option.Title.GetFormattedText()}\"");
                    await UiHelper.Click(option);
                }
            }
            Report.Check("victory screen shown", NOverlayStack.Instance?.Peek() is NGameOverScreen);
        });
    }

    private static async Task Step(string name, Func<Task> body)
    {
        Report.TakeErrors();
        try
        {
            await body().WaitAsync(TimeSpan.FromSeconds(40));
        }
        catch (Exception e)
        {
            Report.Check(name, false, "exception " + e);
        }
        List<string> errors = Report.TakeErrors();
        Report.Check($"{name}: no error logged", errors.Count == 0, string.Join(" || ", errors));
    }
}
