using Godot;
using HarmonyLib;
using KasenIbaraki.Relics;
using KasenIbaraki.Rules;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace KasenIbaraki.Visuals;

/// <summary>
/// Shows the animals, the detached arm and the Vow of one Kasen. It looks at the fight at each frame and never changes it, and the
/// rules never wait for it: nothing here can differ between two players.
/// </summary>
internal sealed class FightView
{
    private const float VowBadgeSize = 46;
    private const float ColumnSize = 0.42f;
    private static readonly Vector2 s_vowPlace = new(72, -318);
    private static readonly Vector2 s_shoulder = new(-50, -235);

    /// <summary>Feet of each animal when Kasen has the left side for herself. The first ones are drawn behind the others.</summary>
    private static readonly (string Name, Vector2 Feet)[] s_places =
    [
        ("kasen_young_dragon", new(-225, -165)), ("kasen_eagle", new(-380, -165)), ("kasen_tiger", new(-185, 0)), ("kasen_raiju", new(-325, 5)),
    ];

    private readonly NCreature _node;
    private readonly Player _player;
    private readonly Node2D _root = new() { Name = "KasenFight" };
    private readonly Sprite2D _vow;
    private readonly Dictionary<KasenAnimal, AnimalView> _animals = [];
    private Creature? _held;
    private Sprite2D? _hand;
    private Vector2 _handPlace;
    private int _grip;
    private int _lapses;

    private FightView(NCreature node)
    {
        _node = node;
        _player = node.Entity.Player!;
        _vow = Picture("badge_vow_kept", VowBadgeSize);
        _vow.Position = s_vowPlace;
        _root.AddChild(_vow);
    }

    internal static IEnumerable<string> AssetPaths =>
        s_places.SelectMany(place => new[] { "idle", "up", "act", "tired" }.Select(state => $"{place.Name}_{state}"))
            .Concat(["arm_fly", "arm_trail", "arm_return", "arm_hold_1", "arm_hold_2", "arm_hold_3"])
            .Concat(["badge_ready", "badge_tired", "badge_vow_kept", "badge_vow_broken"])
            .Select(PathOf);

    /// <summary>Length of a move compared to the normal speed. Zero: no move at all.</summary>
    internal static float Pace => SaveManager.Instance.PrefsSave.FastMode switch
    {
        FastModeType.Instant => 0f,
        FastModeType.Fast => 0.55f,
        _ => 1f,
    };

    internal static Texture2D Load(string name) => PreloadManager.Cache.GetTexture2D(PathOf(name));

    internal static Sprite2D Picture(string name, float height)
    {
        Texture2D texture = Load(name);
        return new Sprite2D { Texture = texture, Scale = Vector2.One * height / texture.GetHeight() };
    }

    private static string PathOf(string name) => $"res://images/kasen/fight/{name}.png";

    private static void Attach(NCreature node)
    {
        FightView view = new(node);
        node.Visuals.AddChild(view._root);
        node.Visuals.MoveChild(view._root, 0); // Behind Kasen.
        node.GetTree().ProcessFrame += view.Tick;
    }

    private void Tick()
    {
        if (!GodotObject.IsInstanceValid(_node))
        {
            ((SceneTree)Engine.GetMainLoop()).ProcessFrame -= Tick;
            return;
        }

        if (!_node.IsInsideTree())
        {
            return;
        }

        _root.Visible = _player.Creature.IsAlive;
        ShowAnimals();
        ShowArm();
        ShowVow();
    }

    private void ShowAnimals()
    {
        List<KasenAnimal> present = IsPackShown ? Pack.Of(_player).ToList() : [];
        foreach (KasenAnimal gone in _animals.Keys.Except(present).ToList())
        {
            _animals.Remove(gone, out AnimalView? view);
            view!.Root.QueueFree();
        }

        bool narrow = IsNarrow;
        float stack = 0;
        int order = 0;
        foreach ((string name, Vector2 feet) in s_places)
        {
            if (present.FirstOrDefault(one => AnimalView.NameOf(one) == name) is not { } animal)
            {
                continue;
            }

            if (!_animals.TryGetValue(animal, out AnimalView? view))
            {
                view = new AnimalView(animal);
                _animals[animal] = view;
                _root.AddChild(view.Root);
            }

            if (view.Root.GetIndex() != order)
            {
                _root.MoveChild(view.Root, order);
            }

            order++;
            if (!narrow)
            {
                view.Show(feet, size: 1f, column: false);
                continue;
            }

            view.Show(new Vector2(PlayerCount > 2 ? 152 : -128, stack), ColumnSize, column: true);
            stack -= view.StandingHeight * ColumnSize + 6;
        }
    }

    private int PlayerCount => _player.Creature.CombatState?.Players.Count ?? 1;

    /// <summary>Another player stands on her left, or enemies do.</summary>
    private bool IsNarrow => PlayerCount > 1 || _player.Creature.CombatState?.Encounter?.FullyCenterPlayers == true;

    /// <summary>From three players on, they stand in two rows and only the local one has room, on her right.</summary>
    private bool IsPackShown => PlayerCount <= 2 || LocalContext.IsMe(_player.Creature);

    private void ShowArm()
    {
        KasenHoldPower? hold = Arm.HoldOf(_player);
        if (hold?.Owner != _held)
        {
            Send(hold);
        }

        if (hold is null || _hand is null || !GodotObject.IsInstanceValid(_hand))
        {
            return;
        }

        NCreature enemy = _hand.GetParent<NCreature>();
        int step = hold.Amount switch { <= 3 => 1, <= 7 => 2, _ => 3 };
        _hand.Texture = Load($"arm_hold_{step}");
        _hand.Position = PlaceOn(enemy);
        _hand.Scale = Vector2.One * SizeOn(enemy) / _hand.Texture.GetHeight();
        _handPlace = _hand.GlobalPosition;
        if (hold.Amount > _grip && Pace > 0)
        {
            _hand.SelfModulate = new Color(1.6f, 1.6f, 1.6f);
            _hand.CreateTween().TweenProperty(_hand, "self_modulate", Colors.White, 0.35 * Pace);
        }

        _grip = hold.Amount;
    }

    /// <summary>The arm leaves for an enemy, goes from one to another, or comes back.</summary>
    private void Send(KasenHoldPower? hold)
    {
        Vector2 from = _held is null ? _node.Visuals.ToGlobal(s_shoulder) : _handPlace;
        if (_hand is not null && GodotObject.IsInstanceValid(_hand))
        {
            _hand.QueueFree();
        }

        _hand = null;
        _held = hold?.Owner;
        _grip = hold?.Amount ?? 0;
        if (hold is null)
        {
            Fly("arm_return", from, _node.Visuals.ToGlobal(s_shoulder), null);
            return;
        }

        if (NCombatRoom.Instance?.GetCreatureNode(hold.Owner) is not { } enemy)
        {
            return;
        }

        Sprite2D hand = Picture("arm_hold_1", SizeOn(enemy));
        _hand = hand;
        enemy.AddChild(hand);
        enemy.MoveChild(hand, enemy.Visuals.GetIndex() + 1); // Over the enemy, under its health bar and its intent.
        hand.Position = PlaceOn(enemy);
        hand.Visible = false;
        Fly("arm_fly", from, hand.GlobalPosition, () => hand.Visible = true);
    }

    /// <summary>On the side Kasen attacks from, a bit further for each other Kasen, so that two hands do not hide each other.</summary>
    private Vector2 PlaceOn(NCreature enemy)
    {
        int rank = _player.RunState.GetPlayerSlotIndex(_player);
        return enemy.Hitbox.Position + enemy.Hitbox.Size * new Vector2(0.45f + 0.2f * rank, 0.6f);
    }

    private static float SizeOn(NCreature enemy) => Math.Clamp(enemy.Hitbox.Size.Y * 0.5f, 80, 130);

    private void Fly(string name, Vector2 from, Vector2 to, Action? arrived)
    {
        if (Pace <= 0 || NCombatRoom.Instance?.CombatVfxContainer is not { } container)
        {
            arrived?.Invoke();
            return;
        }

        bool leaves = name == "arm_fly";
        Sprite2D arm = Picture(name, 66);
        if (leaves)
        {
            Sprite2D trail = new() { Texture = Load("arm_trail"), FlipH = true, ShowBehindParent = true };
            trail.Position = new Vector2(-(arm.Texture.GetWidth() + trail.Texture.GetWidth()) * 0.45f, 0);
            arm.AddChild(trail);
        }

        container.AddChild(arm);
        arm.Scale *= _node.Visuals.GlobalScale.Abs();
        arm.GlobalPosition = from;
        // The open hand points to the right, the closed one to the left.
        float angle = (to - from).Angle() + (leaves ? 0 : Mathf.Pi);
        arm.Rotation = angle;
        arm.FlipV = Mathf.Cos(angle) < 0;

        Tween tween = arm.CreateTween();
        tween.TweenProperty(arm, "global_position", to, 0.28 * Pace).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        if (arrived is not null)
        {
            tween.TweenCallback(Callable.From(() =>
            {
                if (_hand is not null && GodotObject.IsInstanceValid(_hand))
                {
                    arrived();
                }
            }));
        }

        tween.TweenProperty(arm, "modulate:a", 0f, 0.1 * Pace);
        tween.TweenCallback(Callable.From(arm.QueueFree));
    }

    private void ShowVow()
    {
        _vow.Visible = Vows.Current(_player) is not null;
        int lapses = Vows.LapsesOf(_player);
        if (lapses > _lapses && Pace > 0)
        {
            Sprite2D broken = Picture("badge_vow_broken", VowBadgeSize);
            broken.Position = s_vowPlace;
            _root.AddChild(broken);
            Tween tween = broken.CreateTween();
            tween.TweenInterval(0.5 * Pace);
            tween.TweenProperty(broken, "position", s_vowPlace + new Vector2(0, 30), 0.5 * Pace);
            tween.Parallel().TweenProperty(broken, "modulate:a", 0f, 0.5 * Pace);
            tween.TweenCallback(Callable.From(broken.QueueFree));
        }

        _lapses = lapses;
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
    private static class CreatureReady
    {
        private static void Postfix(NCreature __instance)
        {
            if (__instance.Entity.Player?.Character is Kasen)
            {
                Attach(__instance);
            }
        }
    }
}
