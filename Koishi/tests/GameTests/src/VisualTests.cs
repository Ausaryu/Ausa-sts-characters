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

namespace KoishiTest;

/// <summary>Écran de sélection, Instinct en combat, marchand, feu de camp et fin de partie. Avec SHOTS=1, des captures à relire.</summary>
public static class VisualTests
{
    public static async Task Run()
    {
        await Step("character select", CharacterSelect);
        await Bench.StartRun();
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        await Step("own assets", OwnAssets);
        await Step("fight left with the drawn hand", Bench.Fight);
        await Step("shop", () => Room(RoomType.Shop, MapPointType.Shop, "shop"));
        await Step("rest site", () => Room(RoomType.RestSite, MapPointType.RestSite, "rest_site"));
        // En dernier : Bench.Clear retire des cartes affichées, et le jeu s'en plaint quand on quitte ensuite ce combat (vu aussi avec des Frappes).
        await Step("combat", Combat);
    }

    private static async Task CharacterSelect()
    {
        NMainMenu menu = NGame.Instance!.MainMenu!;
        NCharacterSelectScreen screen = menu.SubmenuStack.GetSubmenuType<NCharacterSelectScreen>();
        screen.InitializeSingleplayer();
        menu.SubmenuStack.Push(screen);
        await Task.Delay(500);
        NCharacterSelectButton button = UiHelper.FindAll<NCharacterSelectButton>(screen).First(b => b.Character is KoishiCharacter);
        button.UnlockIfPossible();
        Report.Check("Koishi is selectable", !button.IsLocked);
        button.Select();
        await Task.Delay(1500);
        List<TextureRect> art = UiHelper.FindAll<TextureRect>(screen).Where(r => r.IsVisibleInTree() && r.Texture?.ResourcePath.StartsWith("res://images/koishi/") == true && r.Size.X > 1000).ToList();
        Report.Check("character select: Koishi's background shown", art.Count > 0, string.Join(", ", art.Select(r => $"{r.Texture.ResourcePath} {r.Size}")));
        await Shot("select");
    }

    private static Task OwnAssets()
    {
        KoishiCharacter c = ModelDb.Character<KoishiCharacter>();
        List<string> missing = c.AssetPaths.Concat(c.AssetPathsCharacterSelect).Append(c.CardPool.EnergyIconPath).Distinct().Where(p => !ResourceLoader.Exists(p)).ToList();
        Report.Check("character assets exist", missing.Count == 0, string.Join(", ", missing));
        return Task.CompletedTask;
    }

    private static async Task Combat()
    {
        await Bench.Fight();
        await Bench.Clear(1);
        for (int i = 0; i < 3; i++)
        {
            await Bench.Give<KoishiImpulse>(PileType.Hand, upgraded: i == 1);
        }
        await Bench.Give<StrikeKoishi>(PileType.Hand);
        await Bench.Give<KoishiWandering>(PileType.Hand);
        await Shown("1 energy", 2, [true, true, false]);
        await Shot("combat");
        await PlayerCmd.SetEnergy(0, Bench.Me);
        await Shown("0 energy", 1, [true, false, false]);
        await PlayerCmd.SetEnergy(3, Bench.Me);
        await Shown("3 energy", 4, [true, true, true]);
    }

    /// <summary>L'Instinct prévu près de l'énergie, le coût de chaque carte Inconsciente et celles qui partiraient, en or.</summary>
    private static async Task Shown(string when, int instinct, bool[] planned)
    {
        await Bench.Settle();
        await Task.Delay(800);
        Label? label = UiHelper.FindAll<Label>(NCombatRoom.Instance!.Ui).SingleOrDefault(l => l.Name == "KoishiInstinct");
        Report.Check($"{when}: expected Instinct shown", label?.Text.Contains(instinct.ToString()) == true, label?.Text ?? "no label");
        List<NCard> cards = UiHelper.FindAll<NCard>(NCombatRoom.Instance.Ui.Hand).Where(c => c.Model is UnconsciousCard).OrderBy(c => c.GlobalPosition.X).ToList();
        Report.Equal($"{when}: Instinct costs", "1, 1, 1", string.Join(", ", cards.Select(c => c.GetNode<Label>("%EnergyLabel").Text)));
        Report.Equal($"{when}: planned cards glow", string.Join(", ", planned), string.Join(", ", cards.Select(Glows)));
    }

    /// <summary>Une surbrillance cachée garde sa couleur : seule la largeur de son shader retombe à zéro.</summary>
    private static bool Glows(NCard card) => card.CardHighlight.Modulate == NCardHighlight.gold
        && ((ShaderMaterial)card.CardHighlight.Material).GetShaderParameter("width").AsSingle() > 0.01f;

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
        string folder = Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("KOISHI_TEST_OUT"))!;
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
