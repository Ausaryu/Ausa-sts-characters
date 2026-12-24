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

namespace MomijiTest;

/// <summary>Joue chaque carte à vitesse normale : son effet doit s'afficher sans erreur, puis tout nettoyer.</summary>
public static class EffectTests
{
    private const int Frames = 6;

    public static async Task Run(string shard)
    {
        int index = int.Parse(shard.Split('/')[0]), count = int.Parse(shard.Split('/')[1]);
        await Bench.StartRun();
        await Bench.Fight();
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        Report.TakeErrors();
        foreach (CardModel canonical in CardTests.AllCards().Where((_, i) => i % count == index))
        {
            string name = canonical.Id.Entry.Replace(MomijiMod.Prefix, "").ToLowerInvariant();
            try
            {
                await One(canonical, name).WaitAsync(TimeSpan.FromSeconds(20));
            }
            catch (Exception e)
            {
                Report.Check($"effect {name}", false, e.ToString());
            }
        }
        if (index == 0)
        {
            await Events();
        }
    }

    private static int Nodes() => NCombatRoom.Instance!.CombatVfxContainer.GetChildCount() + NCombatRoom.Instance.BackCombatVfxContainer.GetChildCount();

    private static async Task One(CardModel canonical, string name)
    {
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Instant;
        await Bench.Clear();
        for (int i = 0; i < 6; i++)
        {
            await Bench.Give<StrikeMomiji>(PileType.Draw);
        }
        Bench.Selector.Next = (_, _, _) => [];
        await Bench.Give<Pawn>(PileType.Hand);
        CardModel card = await Bench.Give(canonical, PileType.Hand);
        await Bench.Settle();
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        await Task.Delay(120);
        int before = Nodes(), most = 0;
        Task play = card.TargetType == TargetType.AnyAlly ? CardTests.PlayOn(card, Bench.Hero) : Bench.Play(card);
        List<Image> shots = [];
        double start = Report.Elapsed;
        while (Report.Elapsed - start < 1.25)
        {
            if (shots.Count < Frames && Report.Elapsed - start > .12 + shots.Count * .17 && await Grab() is { } image)
            {
                shots.Add(image);
            }
            most = Math.Max(most, Nodes());
            await NGame.Instance!.AwaitProcessFrame();
        }
        await play;
        await Bench.WaitUntil(() => Nodes() <= before, 4, "effect cleaned up");
        List<string> errors = Report.TakeErrors();
        Report.Check($"effect {name}", most > before && errors.Count == 0, $"nodes {before}>{most}>{Nodes()} {string.Join(" || ", errors)}");
        Save(shots, name);
    }

    /// <summary>Riposte et promotion, hors d'une carte.</summary>
    private static async Task Events()
    {
        await Bench.Clear();
        await Bench.Power<RipostePower>(Bench.Hero, 4);
        await CreatureCmd.GainBlock(Bench.Hero, 20m, ValueProp.Unpowered, null);
        int before = Nodes();
        Task attack = MechanicsTests.Attack(Bench.Enemies[0], 6);
        Report.Check("riposte shows an effect", Nodes() > before);
        await Shots("event_riposte", 50);
        await attack;
        Pawn pawn = await Bench.Give<Pawn>(PileType.Hand);
        Task promote = PromotionCmd.Advance(Bench.Ctx, pawn, 2);
        await Shots("event_promote", 80);
        await promote;
        List<string> errors = Report.TakeErrors();
        Report.Check("events: no error", errors.Count == 0, string.Join(" || ", errors));
    }

    private static async Task Shots(string name, int gap)
    {
        List<Image> shots = [];
        for (int i = 0; i < Frames; i++)
        {
            await Task.Delay(gap);
            if (await Grab() is { } image)
            {
                shots.Add(image);
            }
        }
        Save(shots, name);
    }

    private static async Task<Image?> Grab()
    {
        Image? image = (await MegaCrit.Sts2.Core.Debug.ViewportCapture.GrabAsync()).Image;
        image?.Resize(640, 360, Image.Interpolation.Bilinear);
        return image;
    }

    /// <summary>Une bande de captures par carte.</summary>
    private static void Save(List<Image> shots, string name)
    {
        if (shots.Count == 0)
        {
            return;
        }
        Image strip = Image.CreateEmpty(640 * Frames, 360, false, shots[0].GetFormat());
        for (int i = 0; i < shots.Count; i++)
        {
            strip.BlitRect(shots[i], new Rect2I(0, 0, 640, 360), new Vector2I(i * 640, 0));
        }
        strip.SaveJpg(Path.Combine(Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("MOMIJI_TEST_OUT")!)!, name + ".jpg"));
    }
}
