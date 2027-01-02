using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KoishiTest;

/// <summary>Le squelette de Koishi (scripts/model_rig.py), et avec un vrai rendu, chaque animation image par image dans frames/.</summary>
public static class RigTests
{
    private const int Width = 780, Height = 780;
    private const float Zoom = 1.5f;

    private static readonly string[] Loops = ["idle_loop", "low_health_loop", "relaxed_loop"], Gestures = ["attack", "cast", "hurt"];

    /// <summary>Une suite de gestes : à quel instant, lequel.</summary>
    private static readonly (string Name, float Length, int Fps, (float At, string Animation)[] Cues)[] Sequences =
    [
        ("idle_loop", 6, 15, [(0, "idle_loop")]),
        ("low_health_loop", 4, 15, [(0, "low_health_loop")]),
        ("relaxed_loop", 8, 15, [(0, "relaxed_loop")]),
        ("attack", 2, 30, [(0, "idle_loop"), (0.4f, "attack")]),
        ("cast", 2.3f, 30, [(0, "idle_loop"), (0.4f, "cast")]),
        ("hurt", 1.7f, 30, [(0, "idle_loop"), (0.4f, "hurt")]),
        ("die", 3.8f, 30, [(0, "idle_loop"), (0.4f, "die")]),
        // Gestes coupés par le suivant : rien ne doit sauter.
        ("combo", 4.4f, 30, [(0, "idle_loop"), (0.2f, "attack"), (0.55f, "attack"), (0.9f, "hurt"), (1.15f, "cast"), (1.7f, "hurt"), (2f, "low_health_loop"), (2.9f, "attack"), (3.1f, "die")]),
    ];

    public static async Task Run()
    {
        Node2D visuals = ResourceLoader.Load<PackedScene>("res://scenes/creature_visuals/koishi.tscn").Instantiate<Node2D>();
        Report.Check("the combat scene carries the game's script", visuals is NCreatureVisuals, visuals.GetType().Name);
        AnimationPlayer player = visuals.GetNode<AnimationPlayer>("Visuals/AnimationPlayer");
        foreach (string name in Loops.Concat(Gestures).Append("die"))
        {
            Report.Check($"{name} exists and loops as expected", player.HasAnimation(name) && player.GetAnimation(name).LoopMode == (Loops.Contains(name) ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None));
        }
        foreach (string name in Loops)
        {
            Report.Check($"{name} ends where it starts", Gap(player.GetAnimation(name)) < 0.02, Gap(player.GetAnimation(name)).ToString("0.000"));
        }
        // Les squelettes des autres personnages du dépôt portent les mêmes noms de nœuds.
        Node2D foreign = new();
        Node2D foreignRig = new() { Name = "Visuals" };
        foreign.AddChild(foreignRig);
        foreignRig.AddChild(new AnimationPlayer { Name = "AnimationPlayer" });
        System.Reflection.MethodInfo playerOf = HarmonyLib.AccessTools.Method("KoishiKomeiji.Core.Patches.RigAnimations:PlayerOf");
        Report.Check("her rig is animated by her mod", playerOf.Invoke(null, [visuals]) == player);
        Report.Check("the rig of another character is left alone", playerOf.Invoke(null, [foreign]) is null);
        foreign.Free();
        if (DisplayServer.GetName() == "headless")
        {
            visuals.Free();
            return;
        }

        SubViewport view = new() { Size = new Vector2I(Width, Height), RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        NGame.Instance!.AddChild(view);
        view.AddChild(new ColorRect { Color = new Color(0.62f, 0.6f, 0.66f), Size = new Vector2(Width, Height) });
        view.AddChild(new ColorRect { Color = new Color(0.5f, 0.48f, 0.54f), Size = new Vector2(Width, 200), Position = new Vector2(0, Height - 130) });
        visuals.Position = new Vector2(Width / 2f, Height - 110);
        visuals.Scale = Vector2.One * Zoom;
        view.AddChild(visuals);
        player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        System.Reflection.MethodInfo play = HarmonyLib.AccessTools.Method("KoishiKomeiji.Core.Patches.RigAnimations:Play");
        foreach ((string name, float length, int fps, (float At, string Animation)[] cues) in Sequences)
        {
            player.Stop();
            int next = 0;
            await Film(view, name, (int)(length * fps), i =>
            {
                while (next < cues.Length && cues[next].At <= i / (float)fps + 0.001f)
                {
                    play.Invoke(null, [player, cues[next++].Animation, "idle_loop"]);
                }
                player.Advance(i == 0 ? 0 : 1.0 / fps);
            });
            Report.Check($"{name}: ends on {cues[^1].Animation} or back to rest", player.AssignedAnimation == (Gestures.Contains(name) ? "idle_loop" : cues[^1].Animation), player.AssignedAnimation);
        }
        visuals.QueueFree();

        Node2D camp = ResourceLoader.Load<PackedScene>("res://scenes/koishi/koishi_camp_rig.tscn").Instantiate<Node2D>();
        camp.Position = new Vector2(Width / 2f, Height - 110);
        camp.Scale = Vector2.One * 0.45f;
        view.AddChild(camp);
        AnimationPlayer campPlayer = camp.GetNode<AnimationPlayer>("AnimationPlayer");
        campPlayer.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        campPlayer.Play("rest_loop");
        await Film(view, "camp", 120, i => campPlayer.Advance(i == 0 ? 0 : 1.0 / 15));
        view.QueueFree();
    }

    /// <summary>Le plus grand écart entre la première et la dernière valeur d'une piste.</summary>
    private static double Gap(Animation animation)
    {
        double worst = 0;
        for (int track = 0; track < animation.GetTrackCount(); track++)
        {
            Variant first = animation.TrackGetKeyValue(track, 0), last = animation.TrackGetKeyValue(track, animation.TrackGetKeyCount(track) - 1);
            worst = Math.Max(worst, first.VariantType switch
            {
                Variant.Type.Float => Math.Abs(Mathf.AngleDifference(first.AsDouble(), last.AsDouble())),
                Variant.Type.Vector2 => first.AsVector2().DistanceTo(last.AsVector2()) / 50,
                _ => first.AsBool() == last.AsBool() ? 0 : 1,
            });
        }
        return worst;
    }

    private static async Task Film(SubViewport view, string name, int frames, Action<int> step)
    {
        string folder = Path.Combine(Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("KOISHI_TEST_OUT"))!, "frames", name);
        Directory.CreateDirectory(folder);
        for (int i = 0; i < frames; i++)
        {
            step(i);
            await view.ToSignal(view.GetTree(), SceneTree.SignalName.ProcessFrame);
            await view.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            view.GetTexture().GetImage().SavePng(Path.Combine(folder, $"{i:000}.png"));
        }
    }
}
