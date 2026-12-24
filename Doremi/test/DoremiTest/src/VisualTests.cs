using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens;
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

/// <summary>Scènes de Doremy dans le jeu : sélection, combat, marchand, feu de camp. Avec un rendu, une capture de chacune.</summary>
public static class VisualTests
{
    public static async Task Run()
    {
        SceneFiles();
        await Step("character select", CharacterSelect);
        await Bench.StartRun();
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        await Step("own assets", OwnAssets);
        await Step("sound volume", SoundVolume);
        await Step("map drawing", MapDrawing);
        await Step("combat", Combat);
        await Step("card trail", CardTrail);
        await Step("transition", Transition);
        await Step("shop", () => Room(RoomType.Shop, MapPointType.Shop, "shop", "Sit"));
        await Step("rest site", () => Room(RoomType.RestSite, MapPointType.RestSite, "rest_site", "Sleep"));
        await Step("death", Death);
    }

    /// <summary>Dernière salle d'une partie gagnée : le dialogue de l'Architecte doit mener à l'écran de fin.</summary>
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

    private static void SceneFiles()
    {
        foreach (string file in DirAccess.GetFilesAt("res://Doremi/scenes"))
        {
            Node? node = ResourceLoader.Load<PackedScene>("res://Doremi/scenes/" + file)?.Instantiate();
            Report.Check($"scene {file} instantiates", node != null);
            node?.Free();
        }
    }

    /// <summary>Les squelettes de Doremy visibles sous ce nœud.</summary>
    private static List<AnimationPlayer> Rigs(Node root) =>
        UiHelper.FindAll<AnimationPlayer>(root).Where(p => p.GetParent() is Node2D body && body.SceneFilePath.EndsWith("doremy_rig.tscn") && body.IsVisibleInTree()).ToList();

    private static void CheckRig(string where, Node root, string animation)
    {
        List<AnimationPlayer> rigs = Rigs(root);
        Report.Check($"{where}: Doremy shown, playing {animation}", rigs.Any(r => r.CurrentAnimation == animation),
            string.Join(", ", rigs.Select(r => $"{r.CurrentAnimation} at {r.GetParent<Node2D>().GlobalPosition}")));
    }

    private static async Task CharacterSelect()
    {
        NMainMenu menu = NGame.Instance!.MainMenu!;
        NCharacterSelectScreen screen = menu.SubmenuStack.GetSubmenuType<NCharacterSelectScreen>();
        screen.InitializeSingleplayer();
        menu.SubmenuStack.Push(screen);
        await Task.Delay(500);
        NCharacterSelectButton button = UiHelper.FindAll<NCharacterSelectButton>(screen).First(b => b.Character is DoremySweet);
        button.UnlockIfPossible();
        Report.Check("Doremy is selectable", !button.IsLocked);
        button.Select();
        await Task.Delay(1500);
        List<TextureRect> art = UiHelper.FindAll<TextureRect>(screen).Where(r => r.IsVisibleInTree() && r.Texture?.ResourcePath.StartsWith("res://Doremi/") == true && r.Size.X > 1000).ToList();
        Report.Check("character select: Doremy's background shown", art.Count > 0, string.Join(", ", art.Select(r => $"{r.Texture.ResourcePath} {r.Size}")));
        await Bench.Shot("select");
    }

    private static async Task Combat()
    {
        await Bench.Fight();
        await Task.Delay(1000);
        Node creature = Bench.Doremy.GetCreatureNode()!;
        CheckRig("combat", creature, "Idle");
        await Bench.Give<CountSheep>(DreamPile.Dream);
        await Bench.Power<NightTerrorPower>(Bench.Enemies[0], 6);
        await SleepCmd.DozeOff(Bench.Ctx, Bench.Enemies[0], Bench.Doremy, null);
        await Task.Delay(1200);
        await Bench.Shot("combat_idle");
        await Bench.Give<Sheep>(DreamPile.Dream);
        TextureButton dream = UiHelper.FindAll<TextureButton>(NCombatRoom.Instance!).First(b => b.Name == DreamPileButton.NodeName);
        Report.Check("Dreamscape button shown", dream.IsVisibleInTree(), dream.GetGlobalRect().ToString());
        dream.EmitSignal(BaseButton.SignalName.Pressed);
        await Task.Delay(900);
        Report.Check("Dreamscape button opens the pile", NCapstoneContainer.Instance!.CurrentCapstoneScreen is NCardPileScreen { Pile.Type: var type } && type == DreamPile.Dream);
        await Bench.Shot("dreamscape_open");
        NCapstoneContainer.Instance.Close();
        await Task.Delay(400);
        foreach (string trigger in new[] { "Attack", "Cast", "Hit" })
        {
            await CreatureCmd.TriggerAnim(Bench.Doremy, trigger, 0f);
            await Task.Delay(120);
            Report.Check($"combat: trigger {trigger} changes the animation", Rigs(creature).Any(r => r.CurrentAnimation != "Idle"), string.Join(",", Rigs(creature).Select(r => r.CurrentAnimation)));
            await Bench.Shot("combat_" + trigger.ToLowerInvariant());
            await Task.Delay(1800);
            CheckRig($"after {trigger}", creature, "Idle");
        }
    }

    /// <summary>Rien n'est emprunté à un autre personnage, et chaque ressource existe.</summary>
    /// <summary>Nos sons doivent suivre le curseur « effets » comme ceux du jeu : au carré.</summary>
    private static async Task SoundVolume()
    {
        MegaCrit.Sts2.Core.Saves.SettingsSave settings = MegaCrit.Sts2.Core.Saves.SaveManager.Instance.SettingsSave;
        (float master, float sfx) = (settings.VolumeMaster, settings.VolumeSfx);
        string path = ModelDb.Character<DoremySweet>().DeathSfx;
        try
        {
            foreach (float slider in new[] { 1f, 0.5f })
            {
                (settings.VolumeMaster, settings.VolumeSfx) = (1f, slider);
                HashSet<ulong> before = Players().Select(p => p.GetInstanceId()).ToHashSet();
                MegaCrit.Sts2.Core.Nodes.Audio.NAudioManager.Instance!.PlayOneShot(path);
                await Task.Delay(200);
                AudioStreamPlayer? player = Players().FirstOrDefault(p => !before.Contains(p.GetInstanceId()));
                Report.Check($"sound volume with the slider at {slider:0.0}", player != null && Mathf.Abs(player.VolumeLinear - slider * slider) < 0.01f, $"{player?.VolumeLinear}");
            }
        }
        finally
        {
            (settings.VolumeMaster, settings.VolumeSfx) = (master, sfx);
        }

        List<AudioStreamPlayer> Players() => UiHelper.FindAll<AudioStreamPlayer>(((SceneTree)Engine.GetMainLoop()).Root).Where(p => p.Stream?.ResourcePath == path).ToList();
    }

    private static Task OwnAssets()
    {
        DoremySweet c = ModelDb.Character<DoremySweet>();
        string[] sounds = [c.CharacterSelectSfx, c.CharacterTransitionSfx, c.AttackSfx, c.CastSfx, c.DeathSfx, c.PowerUpSfx];
        foreach (string sound in sounds)
        {
            // Un AudioStreamRandomizer n'a pas de durée propre : on vérifie chacune de ses variantes.
            AudioStreamRandomizer? random = ResourceLoader.Exists(sound) ? ResourceLoader.Load<AudioStream>(sound) as AudioStreamRandomizer : null;
            double[] lengths = Enumerable.Range(0, random?.StreamsCount ?? 0).Select(i => random!.GetStream(i)?.GetLength() ?? 0).ToArray();
            int expected = sound.EndsWith("/attack.tres") || sound.EndsWith("/cast.tres") ? 4 : 1;
            Report.Check($"sound {sound}", lengths.Length == expected && lengths.All(l => l > 0.5), string.Join(", ", lengths.Select(l => $"{l:0.00}s")));
        }
        IEnumerable<string> paths = c.AssetPaths.Concat(c.AssetPathsCharacterSelect).Concat(sounds).Append(c.CardPool.EnergyIconPath).Append(c.TrailPath)
            .Append(MegaCrit.Sts2.Core.Helpers.EnergyIconHelper.GetPath(c.RelicPool.EnergyColorName)).Append(MegaCrit.Sts2.Core.Helpers.EnergyIconHelper.GetPath(c.PotionPool.EnergyColorName)).Distinct();
        foreach (string path in paths)
        {
            Report.Check($"own asset {path}", path.StartsWith("res://Doremi/") && ResourceLoader.Exists(path));
        }
        return Task.CompletedTask;
    }

    private static async Task MapDrawing()
    {
        MegaCrit.Sts2.Core.Nodes.Screens.Map.NMapScreen map = MegaCrit.Sts2.Core.Nodes.Screens.Map.NMapScreen.Instance!;
        map.Open();
        await Task.Delay(1500);
        Vector2 start = map.Drawings.GetGlobalTransform().AffineInverse() * new Vector2(700, 420);
        map.Drawings.BeginLineLocal(start, MegaCrit.Sts2.Core.Nodes.Screens.Map.DrawingMode.Drawing);
        for (int i = 1; i <= 60; i++)
        {
            map.Drawings.UpdateCurrentLinePositionLocal(start + new Vector2(i * 9, 90 * Mathf.Sin(i * 0.2f)));
        }
        map.Drawings.StopLineLocal();
        await Task.Delay(400);
        List<Line2D> lines = UiHelper.FindAll<Line2D>(map.Drawings);
        Report.Check("map drawing is midnight blue", lines.Any(l => l.DefaultColor == DoremySweet.Midnight), string.Join(",", lines.Select(l => l.DefaultColor)));
        await Bench.Shot("map");
        map.Close();
    }

    private static async Task CardTrail()
    {
        Control card = new() { Position = new Vector2(400, 700) };
        NRun.Instance!.AddChild(card);
        var trail = MegaCrit.Sts2.Core.Nodes.Vfx.NCardTrailVfx.Create(card, ModelDb.Character<DoremySweet>().TrailPath);
        Report.Check("card trail created", trail != null);
        if (trail == null)
        {
            return;
        }
        NRun.Instance!.AddChild(trail);
        for (int i = 0; i < 45; i++)
        {
            card.Position = new Vector2(400 + i * 20, 700 - 420 * Mathf.Sin(i * Mathf.Pi / 60));
            await NGame.Instance!.AwaitProcessFrame();
        }
        await Bench.Shot("trail");
        trail.QueueFree();
        card.QueueFree();
    }

    private static async Task Transition()
    {
        string path = ModelDb.Character<DoremySweet>().CharacterSelectTransitionPath;
        Task fade = NGame.Instance!.Transition.FadeOut(3f, path);
        await Task.Delay(1500);
        float value = NGame.Instance.Transition.Material is ShaderMaterial m ? m.GetShaderParameter("threshold").AsSingle() : -1;
        Report.Check("transition is running", value is > 0 and < 1, $"threshold {value}");
        await Bench.Shot("transition");
        await fade;
        await NGame.Instance.Transition.FadeIn(0.3f);
    }

    private static async Task Room(RoomType type, MapPointType point, string shot, string animation)
    {
        await RunManager.Instance.EnterRoomDebug(type, point, null, showTransition: false).WaitAsync(TimeSpan.FromSeconds(20));
        await Task.Delay(2500);
        CheckRig(shot, NRun.Instance!, animation);
        await Bench.Shot(shot);
    }

    private static async Task Death()
    {
        await Bench.Fight();
        await CreatureCmd.Kill(Bench.Doremy);
        await Task.Delay(700);
        CheckRig("death", NGame.Instance!, "Dead");   // l'écran de fin déplace le personnage
        await Bench.Shot("death");
        await Task.Delay(2500);
        await Bench.Shot("game_over");
    }
}
