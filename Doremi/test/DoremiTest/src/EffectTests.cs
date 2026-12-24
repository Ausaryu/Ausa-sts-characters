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

namespace DoremiTest;

/// <summary>Joue chaque carte à vitesse normale : son effet doit s'afficher sans erreur, puis tout nettoyer et rendre Doremy visible au repos.</summary>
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
            string name = canonical.Id.Entry.Replace(DoremiMod.Prefix, "").ToLowerInvariant();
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
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Give<DefendDoremi>(PileType.Hand);
        CardModel card = await Bench.Give(canonical, PileType.Hand);
        await Bench.Settle();
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        await Task.Delay(120);
        int before = Nodes(), most = 0;
        bool posed = false;
        Node2D body = SpriteAnimations.BodyOf(Bench.Doremy.GetCreatureNode()!)!;
        AnimationPlayer rig = SpriteAnimations.PlayerOf(Bench.Doremy.GetCreatureNode()!)!;
        Vector2 home = body.Position;
        Task play = card.TargetType == TargetType.AnyAlly ? CardTests.PlayOn(card, Bench.Doremy, true) : Bench.Play(card);
        List<Image> shots = [];
        double start = Report.Elapsed;
        while (Report.Elapsed - start < 1.25)
        {
            if (shots.Count < Frames && Report.Elapsed - start > .12 + shots.Count * .17 && await Grab() is { } image)
            {
                shots.Add(image);
            }
            most = Math.Max(most, Nodes());
            posed |= !body.Visible || rig.CurrentAnimation != "Idle";
            await NGame.Instance!.AwaitProcessFrame();
        }
        await play;
        await Bench.WaitUntil(() => Nodes() <= before && body.Visible && rig.CurrentAnimation == "Idle", 4, "effect cleaned up");
        List<string> errors = Report.TakeErrors();
        Report.Check($"effect {name}", most > before && posed && body.Position == home && errors.Count == 0, $"nodes {before}>{most}>{Nodes()}, posed {posed} {string.Join(" || ", errors)}");
        Save(shots, name);
    }

    /// <summary>Sommeil, réveil avec Terreur nocturne, Dévorer, Réveil d'une carte et victoire.</summary>
    private static async Task Events()
    {
        await Bench.Clear();
        Creature enemy = Bench.Enemies[0];
        Node node = enemy.GetCreatureNode()!;
        await Bench.Power<NightTerrorPower>(enemy, 6);
        await SleepCmd.DozeOff(Bench.Ctx, enemy, Bench.Doremy, null);
        await Shots("event_doze", 300);
        Report.Check("dozing enemy has its sheep", node.GetNodeOrNull("DoremiDoze") != null);
        Task wake = SleepCmd.WakeUp(Bench.Ctx, enemy);
        await Shots("event_wake", 90);
        await wake;
        Report.Check("the sheep leaves on waking", node.GetNodeOrNull("DoremiDoze") == null);
        DreamVfx.Devour(Bench.Doremy);
        await Shots("event_devour", 60);
        DreamVfx.Awaken(Bench.Doremy);
        await Shots("event_awaken", 80);
        foreach (Creature foe in Bench.Enemies)
        {
            await CreatureCmd.Kill(foe);
        }
        await CombatManager.Instance.CheckWinCondition();
        await Task.Delay(300);
        string pose = SpriteAnimations.PlayerOf(Bench.Doremy.GetCreatureNode()!)!.CurrentAnimation;
        Report.Check("victory pose", pose == "Victory", pose);
        await Shots("event_victory", 250);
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
        strip.SaveJpg(Path.Combine(Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("DOREMI_TEST_OUT")!)!, name + ".jpg"));
    }
}
