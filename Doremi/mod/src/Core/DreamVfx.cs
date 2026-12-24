using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace Doremi.Core;

/// <summary>
/// Effets visuels de Doremy, faits de nœuds simples et d'interpolations (images de la planche, découpées par scripts/vfx.py).
/// Chaque effet crée tout d'un coup, se nettoie seul et renvoie le délai avant l'impact, en secondes.
/// Purement visuel : aucun effet ne touche à la partie ni à ses générateurs aléatoires.
/// </summary>
public sealed class DreamVfx
{
    public static readonly Color Violet = new("A98BFF"), Blue = new("7C96FF"), Gold = new("FFD778"), Crimson = new("FF4A66"), Azure = new("7FDCFF"), Ochre = new("FFB655");

    /// <summary>Voiles du décor.</summary>
    public static readonly Color Midnight = new(.04f, .05f, .2f, .75f), Dread = new(.2f, .01f, .06f, .75f);

    private const string DozeName = "DoremiDoze", HomeMeta = "doremi_home";

    private readonly Control _front, _back;
    private readonly float _speed;
    private readonly Creature _caster;
    private readonly Node2D? _body;

    /// <summary>Centre et pieds de Doremy, puis des cibles.</summary>
    public Vector2 From { get; }
    public Vector2 Feet { get; }
    public IReadOnlyList<Vector2> Targets { get; }

    private Vector2 Target => Targets[0];
    private Vector2 Screen => _front.GetViewportRect().Size;

    private DreamVfx(NCombatRoom room, NCreature caster, IReadOnlyList<Vector2> targets)
    {
        _front = room.CombatVfxContainer;
        _back = room.BackCombatVfxContainer;
        _speed = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 1.6f : 1f;
        _caster = caster.Entity;
        _body = SpriteAnimations.BodyOf(caster);
        From = caster.VfxSpawnPosition;
        Feet = caster.GetBottomOfHitbox();
        Targets = targets.Count > 0 ? targets : [From];
    }

    /// <summary>Joue un effet depuis <paramref name="caster"/> et attend l'impact. Sans effet en mode instantané ou sans écran de combat.</summary>
    public static async Task Play(Creature caster, IEnumerable<Creature> targets, Func<DreamVfx, float> effect)
    {
        float wait = 0f;
        try
        {
            if (NonInteractiveMode.IsActive || SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant
                || NCombatRoom.Instance is not { } room || room.GetCreatureNode(caster) is not { } node)
            {
                return;
            }
            List<Vector2> points = targets.Select(t => room.GetCreatureNode(t)).OfType<NCreature>().Select(n => n.VfxSpawnPosition).ToList();
            DreamVfx fx = new(room, node, points);
            wait = effect(fx) / fx._speed;
        }
        catch (Exception e)
        {
            // Un effet raté ne doit jamais interrompre la partie.
            Log.Error($"[{DoremiMod.Id}] effect failed: {e.Message}");
        }
        if (wait > 0f)
        {
            await Cmd.Wait(wait);
        }
    }

    // ───────────── Briques ─────────────

    /// <summary>Nombre d'images des bandes animées (scripts/vfx.py) ; une seule pour les autres.</summary>
    private static readonly Dictionary<string, int> Frames = new()
    {
        ["burst"] = 7, ["ground"] = 3, ["splat"] = 3, ["rings"] = 2, ["orb"] = 3, ["sphere"] = 2, ["ram"] = 5, ["beast"] = 5,
    };

    private static Texture2D Tex(string name) => ResourceLoader.Load<Texture2D>($"res://Doremi/images/vfx/{name}.png");
    private static float Rand(float a, float b) => (float)GD.RandRange((double)a, b);
    private static Color Clear(Color c) => new(c.R, c.G, c.B, 0f);
    private static Vector2 Scatter(float x, float y) => new(Rand(-x, x), Rand(-y, y));

    private Tween Tween(Node node)
    {
        Tween tween = node.CreateTween();
        tween.SetSpeedScale(_speed);
        return tween;
    }

    /// <summary>Image de la planche. Avec une couleur, prend la version grise et la teinte.</summary>
    private Sprite2D Sprite(string name, Vector2 at, float scale = 1.6f, Color? tint = null, bool back = false)
    {
        Sprite2D sprite = new()
        {
            Texture = Tex(tint == null ? name : name + "_g"), Hframes = Frames.GetValueOrDefault(name, 1), Scale = Vector2.One * scale,
            Modulate = tint ?? Colors.White, TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        (back ? _back : _front).AddChild(sprite);
        sprite.GlobalPosition = at;
        return sprite;
    }

    /// <summary>Joue la bande une fois après le délai, puis la supprime.</summary>
    private void Once(string name, Vector2 at, float scale, Color? tint = null, float delay = 0f, float fps = 18f, bool back = false)
    {
        Sprite2D sprite = Sprite(name, at, scale, tint, back);
        sprite.Visible = false;
        Tween tween = Tween(sprite);
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() => sprite.Visible = true));
        for (int i = 0; i < sprite.Hframes; i++)
        {
            int frame = i;
            tween.TweenCallback(Callable.From(() => sprite.Frame = frame));
            tween.TweenInterval(1f / fps);
        }
        tween.TweenCallback(Callable.From(sprite.QueueFree));
    }

    /// <summary>Fait défiler la bande en boucle pendant la vie de l'élément.</summary>
    private void Loop(Sprite2D sprite, float fps)
    {
        if (sprite.Hframes < 2)
        {
            return;
        }
        Tween tween = Tween(sprite);
        tween.SetLoops();
        for (int i = 0; i < sprite.Hframes; i++)
        {
            int frame = i;
            tween.TweenCallback(Callable.From(() => sprite.Frame = frame));
            tween.TweenInterval(1f / fps);
        }
    }

    /// <summary>Apparition puis disparition, supprimé à la fin.</summary>
    private void Fade(CanvasItem item, float delay, float fadeIn, float hold, float fadeOut)
    {
        Color color = item.Modulate;
        item.Modulate = Clear(color);
        Tween tween = Tween(item);
        tween.TweenInterval(delay);
        tween.TweenProperty(item, "modulate", color, fadeIn);
        tween.TweenInterval(hold);
        tween.TweenProperty(item, "modulate", Clear(color), fadeOut);
        tween.TweenCallback(Callable.From(item.QueueFree));
    }

    private void Grow(Node2D node, float delay, float from, float to, float time, Tween.TransitionType trans = Godot.Tween.TransitionType.Back)
    {
        node.Scale = Vector2.One * from;
        Tween tween = Tween(node);
        tween.TweenInterval(delay);
        tween.TweenProperty(node, "scale", Vector2.One * to, time).SetEase(Godot.Tween.EaseType.Out).SetTrans(trans);
    }

    private void Spin(Node2D node, float degrees, float time) =>
        Tween(node).TweenProperty(node, "rotation_degrees", node.RotationDegrees + degrees, time);

    private void Shake(ShakeStrength strength, float delay)
    {
        Tween tween = Tween(_front);
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() => NGame.Instance?.ScreenShake(strength, ShakeDuration.Short)));
    }

    /// <summary>Petits morceaux projetés en gerbe : perles, laine ou pages.</summary>
    private void Bits(string texture, Vector2 at, int count, float reach, float delay = 0f, float scale = 1.2f, Color? tint = null)
    {
        for (int i = 0; i < count; i++)
        {
            Sprite2D bit = Sprite(texture, at, scale * Rand(.6f, 1.1f), tint);
            Vector2 end = at + Vector2.FromAngle(Rand(0f, Mathf.Tau)) * reach * Rand(.5f, 1f) + Vector2.Down * reach * .3f;
            Fly(bit, at, end, reach * .35f, Rand(.35f, .6f), delay, Rand(-220f, 220f));
        }
    }

    /// <summary>Impact : éclat rose de la planche, plus gros et avec secousse quand le coup est fort.</summary>
    private void Impact(Vector2 at, float delay, float power = 1f, Color? tint = null)
    {
        if (power < 1.3f)
        {
            Once("splat", at, 1.1f + power * .4f, tint, delay, 14f);
            Bits("dot", at, 4, 90f, delay, 1f, tint);
            return;
        }
        Once("burst", at, .45f + power * .45f, tint, delay, 20f);
        Bits("dot", at, (int)(5 * power), 130f * power, delay, 1.4f, tint);
        Shake(power >= 2f ? ShakeStrength.Medium : ShakeStrength.Weak, delay);
    }

    /// <summary>Fait voler un élément de a à b en cloche ; <paramref name="trail"/> laisse des perles derrière lui.</summary>
    private void Fly(Sprite2D sprite, Vector2 a, Vector2 b, float height, float time, float delay = 0f, float spin = 0f, bool trail = false, Color? tint = null)
    {
        Vector2 middle = (a + b) / 2f + Vector2.Up * height * 2f;
        sprite.Visible = false;
        sprite.GlobalPosition = a;
        int dropped = 0;
        Tween tween = Tween(sprite);
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() => sprite.Visible = true));
        tween.TweenMethod(Callable.From<float>(t =>
        {
            sprite.GlobalPosition = a.Lerp(middle, t).Lerp(middle.Lerp(b, t), t);
            if (trail && t * 7f > dropped)
            {
                dropped++;
                Sprite2D dot = Sprite("dot", sprite.GlobalPosition, 1.3f, tint);
                Grow(dot, 0f, 1.3f, .2f, .3f, Godot.Tween.TransitionType.Linear);
                Fade(dot, 0f, .01f, .1f, .2f);
            }
        }), 0f, 1f, time);
        tween.TweenCallback(Callable.From(sprite.QueueFree));
        if (spin != 0f)
        {
            Spin(sprite, spin, delay + time);
        }
        Loop(sprite, 14f);
    }

    /// <summary>Assombrit ou colore le décor, derrière les personnages.</summary>
    private void Veil(Color color, float hold)
    {
        ColorRect veil = new() { Color = Colors.White, Modulate = color, MouseFilter = Control.MouseFilterEnum.Ignore };
        _back.AddChild(veil);
        veil.Size = Screen * 1.3f;
        veil.GlobalPosition = -Screen * .15f;
        Fade(veil, 0f, .2f, hold, .45f);
    }

    // ───────────── Effets communs ─────────────

    /// <summary>Souffle au sol, aux pieds de Doremy.</summary>
    public float Ground(Color? tint = null, float size = 1f)
    {
        Once("ground", Feet, size, tint, fps: 9f, back: true);
        return .08f;
    }

    /// <summary>Bulle de rêve qui enveloppe Doremy puis éclate : gains de Blocage.</summary>
    public float Bubble(string? floating = null, int count = 6, float size = 1.6f)
    {
        Ground();
        Sprite2D sphere = Sprite("sphere", From, 1.4f);
        sphere.Modulate = new Color(1f, 1f, 1f, .32f);
        Loop(sphere, 6f);
        Grow(sphere, 0f, .3f, 1.4f, .28f);
        Fade(sphere, 0f, .05f, .5f, .08f);
        Once("burst", From, 1.05f, delay: .6f, fps: 22f);
        if (floating != null)
        {
            for (int i = 0; i < count; i++)
            {
                float start = i * Mathf.Tau / count;
                Sprite2D item = Sprite(floating, From, size);
                Tween(item).TweenMethod(Callable.From<float>(t =>
                {
                    float angle = start + t * 3.6f;
                    item.GlobalPosition = From + new Vector2(Mathf.Cos(angle) * 170f, Mathf.Sin(angle) * 135f);
                }), 0f, 1f, .85f);
                Fade(item, 0f, .1f, .5f, .2f);
            }
        }
        return .12f;
    }

    /// <summary>Orbes de rêve lancés sur chaque cible.</summary>
    public float Orbs(int each = 1, float size = 1.1f, float power = 1f, Color? tint = null)
    {
        const float time = .28f;
        foreach (Vector2 target in Targets)
        {
            for (int i = 0; i < each; i++)
            {
                float height = each == 1 ? 45f : (i - (each - 1) / 2f) * 120f;
                Vector2 end = each == 1 ? target : target + Scatter(45f, 55f);
                Fly(Sprite("orb", From, size, tint), From + new Vector2(60f, -25f), end, height, time, i * .06f, trail: true, tint: tint);
                Impact(end, time + i * .06f, i == 0 ? power : .5f, tint);
            }
        }
        return time;
    }

    /// <summary>Objet de la planche lancé sur chaque cible.</summary>
    public float Throw(string texture, float size = 1.6f, float height = 80f, float spin = 540f, int count = 1, float power = 1f, string? debris = null, Color? tint = null)
    {
        const float time = .3f;
        foreach (Vector2 target in Targets)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 end = i == 0 ? target : target + Scatter(55f, 65f);
                Fly(Sprite(texture, From, size, tint), From + new Vector2(55f, -30f), end, height + i * 40f, time, i * .06f, spin);
                Impact(end, time + i * .06f, i == 0 ? power : .5f, tint);
            }
            if (debris != null)
            {
                Bits(debris, target, 8, 150f, time, 1.5f);
            }
        }
        return time;
    }

    /// <summary>Ballons qui dérivent vers les cibles et éclatent.</summary>
    public float Balloons(int each = 2)
    {
        foreach (Vector2 target in Targets)
        {
            for (int i = 0; i < each; i++)
            {
                Vector2 end = target + Scatter(50f, 60f);
                Fly(Sprite("balloon", From, 1.1f), From + new Vector2(40f, -60f), end, 70f + i * 40f, .42f, i * .07f, 16f);
                Impact(end, .42f + i * .07f, .8f, Crimson);
            }
        }
        return .42f;
    }

    /// <summary>Croissants tranchants qui s'abattent en croix sur les cibles.</summary>
    public float Blades(Color? tint = null, int count = 2, float size = 1f, float power = 1f)
    {
        const float swing = .15f;
        foreach (Vector2 target in Targets)
        {
            for (int i = 0; i < count; i++)
            {
                float delay = i * .09f, side = i % 2 == 0 ? 1f : -1f;
                Vector2 end = target + new Vector2(0f, (i / 2) * 30f - 10f);
                Sprite2D blade = Sprite("blade", end, size, tint);
                blade.FlipH = side > 0f;
                blade.GlobalPosition = end + new Vector2(150f * side, -170f);
                blade.RotationDegrees = -50f * side;
                Tween tween = Tween(blade);
                tween.TweenInterval(delay);
                tween.TweenProperty(blade, "global_position", end + new Vector2(-45f * side, 45f), swing).SetEase(Godot.Tween.EaseType.In).SetTrans(Godot.Tween.TransitionType.Cubic);
                Tween turn = Tween(blade);
                turn.TweenInterval(delay);
                turn.TweenProperty(blade, "rotation_degrees", 60f * side, swing + .1f);
                Fade(blade, delay, .04f, swing, .14f);
                Impact(end, delay + swing, i == 0 ? power : .7f, tint);
            }
        }
        return swing;
    }

    /// <summary>Petits moutons de laine qui sautent sur la cible, ou autour de Doremy quand <paramref name="land"/> est vrai.</summary>
    public float Sheep(int count = 1, float size = 1.6f, bool land = false, Color? shade = null, float power = .8f)
    {
        float time = land ? .6f : .4f;
        for (int i = 0; i < count; i++)
        {
            Sprite2D sheep = Sprite("sheep", From, size);
            sheep.Modulate = shade ?? Colors.White;
            Vector2 a = Feet + new Vector2(-20f, -45f), b = land ? Feet + new Vector2(130f + i * 65f, -30f) : Target + (i == 0 ? Vector2.Zero : Scatter(50f, 40f));
            Fly(sheep, a, b, 75f, time, i * .09f);
            Bits("wool", b, 5, 80f, time + i * .09f, 1.1f);
            if (!land)
            {
                Impact(b, time + i * .09f, power);
            }
        }
        return time * (land ? .35f : 1f);
    }

    /// <summary>Troupeau de béliers qui traverse tout l'écran.</summary>
    public float Stampede(int rams, float power, int sheep = 0)
    {
        const float time = .75f;
        for (int i = 0; i < rams + sheep; i++)
        {
            bool big = i < rams;
            float y = Feet.Y - (big ? 90f : 30f) + Rand(-45f, 60f), delay = i * .06f;
            Sprite2D runner = Sprite(big ? "ram" : "sheep", new Vector2(-250f, y), big ? 1.2f : Rand(1.3f, 1.9f));
            runner.ZIndex = (int)((y - Feet.Y) / 12f) + 10;
            Loop(runner, 16f);
            Tween tween = Tween(runner);
            tween.TweenInterval(delay);
            tween.TweenMethod(Callable.From<float>(t =>
                runner.GlobalPosition = new Vector2(Mathf.Lerp(-250f, Screen.X + 250f, t), y - Mathf.Abs(Mathf.Sin(t * Mathf.Pi * 4f)) * 45f)), 0f, 1f, time);
            tween.TweenCallback(Callable.From(runner.QueueFree));
        }
        if (Targets.Count == 1 && Target == From)
        {
            return .3f;
        }
        foreach (Vector2 target in Targets)
        {
            Impact(target, time * .62f, power);
            Bits("wool", target, 7, 150f, time * .62f, 1.4f);
        }
        return time * .62f;
    }

    /// <summary>
    /// Doremy elle-même fonce : assise sur son bélier (« ram ») ou sur son croissant de lune (« moon »), ou changée en
    /// chimère (« beast »), qui prend alors sa place. Elle retombe ensuite chez elle avec la pose <paramref name="back"/>.
    /// </summary>
    public float Ride(string mount, string back, float size = 1.6f, float power = 1.5f, bool through = false, Color? tint = null)
    {
        float reach = through ? .55f : .3f;
        Vector2 middle = new(Targets.Average(t => t.X), Targets.Average(t => t.Y));
        Node2D? body = _body;
        Vector2 home = body?.Position ?? Vector2.Zero;
        if (body != null)
        {
            // Une course peut en interrompre une autre : garder la place d'origine.
            home = body.GetMeta(HomeMeta, home).AsVector2();
            body.SetMeta(HomeMeta, home);
        }
        Node2D rider;
        float low = Feet.Y;
        if (mount == "moon")                    // le croissant fait partie du squelette
        {
            rider = new Node2D();
            _front.AddChild(rider);
        }
        else
        {
            Sprite2D sprite = Sprite(mount, From, size, back: mount == "ram");
            Loop(sprite, 14f);
            low -= sprite.Texture.GetHeight() * size * .5f;
            rider = sprite;
        }
        Vector2 start = new(From.X, low), end = through ? new Vector2(Screen.X + 400f, low) : new Vector2(middle.X - 60f, Mathf.Min(low, middle.Y + 40f));
        rider.GlobalPosition = start;
        if (body != null && mount == "beast")
        {
            body.Visible = false;
        }
        else if (body != null)
        {
            // Elle suit sa monture, à la même taille qu'au repos. Sur le bélier, l'assise (184 px au-dessus de son origine) se pose sur la laine.
            Vector2 seat = mount == "ram" ? new Vector2(-25f, (Feet.Y - low) * -.62f + 184f) : Vector2.Zero;
            rider.AddChild(new RemoteTransform2D { UpdateRotation = false, UpdateScale = false, Position = seat / rider.Scale, RemotePath = body.GetPath() });
            SpriteAnimations.PlayNow(_caster, mount == "ram" ? "Ride" : "MoonRide");
        }
        Tween tween = Tween(rider);
        tween.TweenProperty(rider, "global_position", start + Vector2.Left * 45f, .1f).SetEase(Godot.Tween.EaseType.Out).SetTrans(Godot.Tween.TransitionType.Quad);
        tween.TweenProperty(rider, "global_position", end, reach).SetEase(Godot.Tween.EaseType.In).SetTrans(Godot.Tween.TransitionType.Quad);
        tween.TweenInterval(.12f);
        tween.TweenCallback(Callable.From(() =>
        {
            Once("burst", rider.GlobalPosition, .8f, fps: 24f);
            rider.QueueFree();
        }));
        // Rendre Doremy visible quoi qu'il arrive à la monture.
        rider.TreeExiting += () =>
        {
            if (body != null && GodotObject.IsInstanceValid(body) && body.IsInsideTree())
            {
                body.Visible = true;
                body.Position = home;
                body.RemoveMeta(HomeMeta);
                Once("ground", Feet, 1f, fps: 9f, back: true);
                SpriteAnimations.PlayNow(_caster, back);
            }
        };
        foreach (Vector2 target in Targets)
        {
            float at = through ? .1f + reach * Mathf.Sqrt(Mathf.Clamp((target.X - start.X) / (end.X - start.X), 0f, 1f)) : .1f + reach;
            Impact(target, at, power, tint);
        }
        return .1f + reach * (through ? .8f : 1f);
    }

    /// <summary>Quelque chose de gros tombe sur les cibles.</summary>
    public float Drop(string texture, float size, float power, float spin = 0f, float fall = .3f, string? debris = null, Color? tint = null)
    {
        foreach (Vector2 target in Targets)
        {
            Sprite2D thing = Sprite(texture, target + new Vector2(-150f, -620f), size, tint);
            Tween tween = Tween(thing);
            tween.TweenProperty(thing, "global_position", target, fall).SetEase(Godot.Tween.EaseType.In).SetTrans(Godot.Tween.TransitionType.Quad);
            tween.TweenProperty(thing, "scale", new Vector2(size * 1.25f, size * .7f), .07f);
            tween.TweenProperty(thing, "modulate", Clear(thing.Modulate), .15f);
            tween.TweenCallback(Callable.From(thing.QueueFree));
            Loop(thing, 12f);
            if (spin != 0f)
            {
                Spin(thing, spin, fall);
            }
            Impact(target, fall, power, tint);
            if (debris != null)
            {
                Bits(debris, target, 12, 220f, fall, 1.8f);
            }
        }
        return fall;
    }

    /// <summary>Onde qui part de Doremy et éclate sur les ennemis.</summary>
    public float Wave(Color? tint, float power = 1f)
    {
        Ground(tint, 1.4f);
        Sprite2D wave = Sprite("burst", From, .5f, tint);
        wave.Frame = 1;
        Grow(wave, 0f, .4f, 5f, .5f, Godot.Tween.TransitionType.Quad);
        Fade(wave, 0f, .03f, .15f, .3f);
        foreach (Vector2 target in Targets)
        {
            Impact(target, .26f, power, tint);
        }
        return .26f;
    }

    /// <summary>Somnolence : des bulles s'envolent vers les cibles, grossissent autour de leur tête et éclatent.</summary>
    public float Drowse(int balls = 3, string? thrown = null, Color? tint = null)
    {
        Ground(tint);
        foreach (Vector2 target in Targets)
        {
            for (int i = 0; i < balls; i++)
            {
                Vector2 end = target + Scatter(60f, 55f) + Vector2.Up * 40f;
                Fly(Sprite("dot", From, Rand(1.4f, 2.4f), tint), From + new Vector2(40f, -40f), end, Rand(30f, 120f), .36f, i * .05f);
            }
            Sprite2D cloud = Sprite("bubbles", target + Vector2.Up * 40f, .2f);
            Grow(cloud, .34f, .2f, .8f, .22f);
            Fade(cloud, .34f, .04f, .22f, .02f);
            Once("rings", target + Vector2.Up * 40f, .8f, tint, .62f, 9f);
            if (thrown != null)
            {
                Fly(Sprite(thrown, From, 1.3f), From + new Vector2(40f, -40f), target + Vector2.Up * 60f, 110f, .36f, 0f, 360f);
            }
        }
        return .34f;
    }

    /// <summary>Songe : portail tourbillonnant au-dessus de Doremy, qui aspire des pages.</summary>
    public float Portal(int pages = 5, Color? tint = null)
    {
        Ground(tint);
        Vector2 at = From + new Vector2(70f, -150f);
        Sprite2D swirl = Sprite("swirl", at, .3f, tint);
        Grow(swirl, 0f, .3f, 1.5f, .25f);
        Spin(swirl, 720f, .95f);
        Fade(swirl, 0f, .05f, .6f, .15f);
        for (int i = 0; i < pages; i++)
        {
            Vector2 start = at + Vector2.FromAngle(Rand(0f, Mathf.Tau)) * Rand(170f, 260f);
            Sprite2D page = Sprite("page", start, 1.3f);
            Grow(page, .1f + i * .06f, 1.3f, .3f, .35f, Godot.Tween.TransitionType.Linear);
            Fly(page, start, at, 25f, .35f, .1f + i * .06f, 300f);
        }
        Once("splat", at, 1.1f, tint, .8f, 14f);
        return .15f;
    }

    /// <summary>Pouvoir : l'icône s'élève dans une bulle de rêve qui éclate.</summary>
    public float Emblem(string icon, bool grand)
    {
        Vector2 above = From + Vector2.Up * 185f;
        float size = grand ? 1.05f : .75f;
        if (grand)
        {
            Veil(Midnight, .8f);
            Once("burst", From, 1.5f, fps: 14f, back: true);
        }
        Ground(size: grand ? 1.5f : 1.1f);
        Sprite2D sphere = Sprite("sphere", From, size);
        sphere.Modulate = new Color(1f, 1f, 1f, .75f);
        Loop(sphere, 6f);
        Rise(sphere, size);
        if (ResourceLoader.Exists(icon))
        {
            Sprite2D emblem = new() { Texture = ResourceLoader.Load<Texture2D>(icon) };
            _front.AddChild(emblem);
            emblem.GlobalPosition = From;
            Rise(emblem, 105f * size / emblem.Texture.GetHeight() * 1.2f);
        }
        Once("burst", above, size, delay: .85f, fps: 22f);
        Bits("dot", above, grand ? 14 : 7, 190f, .85f, 1.5f);
        return .2f;

        void Rise(Node2D node, float scale)
        {
            Grow(node, 0f, .1f, scale, .35f);
            Tween(node).TweenProperty(node, "global_position", above, .4f).SetEase(Godot.Tween.EaseType.Out).SetTrans(Godot.Tween.TransitionType.Cubic);
            Fade(node, 0f, .05f, .8f, .05f);
        }
    }

    /// <summary>Flash de réveil : tout s'illumine.</summary>
    public float Dawn()
    {
        Veil(new Color(1f, .82f, .55f, .55f), .35f);
        Sprite2D flash = Sprite("flash", From, .2f, back: true);
        Grow(flash, 0f, .2f, 6f, .45f, Godot.Tween.TransitionType.Quad);
        Fade(flash, 0f, .05f, .1f, .35f);
        Once("burst", From, 2f, Gold, .1f, 14f);
        Bits("page", From, 9, 300f, .12f, 1.5f);
        return .3f;
    }

    /// <summary>La trompette : anneaux sonores jusqu'aux cibles.</summary>
    public float Trumpet()
    {
        foreach (Vector2 target in Targets)
        {
            for (int i = 0; i < 3; i++)
            {
                Sprite2D ring = Sprite("rings", From, .3f, Gold);
                Vector2 end = target;
                Grow(ring, i * .08f, .3f, 1f, .3f, Godot.Tween.TransitionType.Linear);
                Fly(ring, From + new Vector2(90f, -40f), end, 0f, .3f, i * .08f);
            }
            Impact(target, .32f, 1.3f, Gold);
        }
        return .32f;
    }

    /// <summary>Le même effet, dans un décor assombri.</summary>
    public float In(Color veil, Func<DreamVfx, float> effect, float hold = .6f)
    {
        Veil(veil, hold);
        return effect(this);
    }

    // ───────────── États durables et événements ─────────────

    /// <summary>L'ennemi s'assoupit : un mouton saute en boucle au-dessus de sa tête, parmi des bulles, tant qu'il dort.</summary>
    public static void StartDozing(Creature enemy) => Silent(() =>
    {
        if (NonInteractiveMode.IsActive || NCombatRoom.Instance?.GetCreatureNode(enemy) is not { } node || node.GetNodeOrNull(DozeName) != null)
        {
            return;
        }
        Node2D doze = new() { Name = DozeName, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        node.AddChild(doze);
        // Au-dessus des intentions, qui doivent rester lisibles.
        doze.GlobalPosition = new Vector2(node.GetTopOfHitbox().X, Mathf.Min(node.GetTopOfHitbox().Y, node.IntentContainer.GlobalPosition.Y) - 25f);
        doze.AddChild(new CpuParticles2D
        {
            Texture = Tex("dot"), Amount = 4, Lifetime = 2.2, Direction = new Vector2(.4f, -1f), Spread = 16f, Gravity = Vector2.Zero,
            InitialVelocityMin = 28f, InitialVelocityMax = 46f, ScaleAmountMin = .5f, ScaleAmountMax = 1.3f, Position = new Vector2(70f, 0f),
            ColorRamp = new Gradient { Colors = [Colors.White, Colors.White, Clear(Colors.White)], Offsets = [0f, .8f, 1f] },
        });
        Sprite2D sheep = new() { Texture = Tex("sheep"), Scale = Vector2.One * 1.1f };
        doze.AddChild(sheep);
        Tween hop = sheep.CreateTween();
        hop.SetLoops();
        hop.TweenMethod(Callable.From<float>(t =>
        {
            sheep.Position = new Vector2(Mathf.Lerp(-75f, 75f, t), -Mathf.Sin(t * Mathf.Pi) * 55f);
            sheep.Rotation = Mathf.Lerp(-.35f, .35f, t);
            sheep.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(Mathf.Sin(t * Mathf.Pi) * 3f, 0f, 1f));
        }), 0f, 1f, 1.3f);
        hop.TweenInterval(.35f);
        _ = Play(enemy, [enemy], fx =>
        {
            fx.Once("rings", fx.From, 1.1f, fps: 7f);
            return 0f;
        });
    });

    /// <summary>Réveil : le mouton disparaît dans un éclat.</summary>
    public static void StopDozing(Creature enemy) => Silent(() =>
    {
        if (NCombatRoom.Instance?.GetCreatureNodeIncludingDying(enemy)?.GetNodeOrNull<Node2D>(DozeName) is not { } doze)
        {
            return;
        }
        Vector2 at = doze.GlobalPosition;
        doze.Name = DozeName + "Done";
        doze.QueueFree();
        _ = Play(enemy, [enemy], fx =>
        {
            fx.Once("splat", at, 1.1f, Gold, fps: 14f);
            fx.Bits("wool", at, 6, 110f);
            return 0f;
        });
    });

    /// <summary>La Terreur nocturne frappe au réveil.</summary>
    public static Task Terror(Creature enemy) => Play(enemy, [enemy], fx => fx.Blades(Crimson, 2, .9f, 1.3f));

    /// <summary>Doremy Dévore : un orbe est aspiré par un tourbillon devant elle.</summary>
    public static void Devour(Creature doremy) => _ = Play(doremy, [], fx =>
    {
        Vector2 at = fx.From + new Vector2(95f, -50f);
        Sprite2D swirl = fx.Sprite("swirl", at, .3f);
        fx.Grow(swirl, 0f, .3f, 1.1f, .2f);
        fx.Spin(swirl, -600f, .7f);
        fx.Fade(swirl, 0f, .04f, .38f, .1f);
        Vector2 start = at + new Vector2(150f, -110f);
        Sprite2D orb = fx.Sprite("orb", start, .9f);
        fx.Grow(orb, 0f, .9f, .2f, .38f, Godot.Tween.TransitionType.Linear);
        fx.Fly(orb, start, at, 30f, .38f, trail: true);
        fx.Once("splat", at, .9f, delay: .42f, fps: 16f);
        return 0f;
    });

    /// <summary>Une carte se Réveille : un ballon file de Doremy vers la main et éclate.</summary>
    public static void Awaken(Creature doremy) => _ = Play(doremy, [], fx =>
    {
        Vector2 hand = new(fx.Screen.X * Rand(.42f, .58f), fx.Screen.Y - 170f);
        fx.Fly(fx.Sprite("balloon", fx.From, .9f), fx.From + Vector2.Up * 60f, hand, 110f, .5f, spin: 20f);
        fx.Impact(hand, .5f, .7f);
        return 0f;
    });

    /// <summary>Victoire : sa pose de victoire, des ballons et ses moutons.</summary>
    public static void Victory(Creature doremy) => _ = Play(doremy, [], fx =>
    {
        SpriteAnimations.PlayNow(doremy, "Victory");
        fx.Once("burst", fx.From, 1.3f, fps: 14f, back: true);
        for (int i = 0; i < 5; i++)
        {
            Vector2 start = fx.Feet + new Vector2(-170f + i * 85f, 0f);
            fx.Fly(fx.Sprite("balloon", start, 1f, back: true), start, start + new Vector2(Rand(-60f, 60f), -900f), 0f, Rand(1.5f, 2.2f), i * .12f, 12f);
        }
        return fx.Sheep(3, 1.4f, land: true);
    });

    private static void Silent(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            Log.Error($"[{DoremiMod.Id}] effect failed: {e.Message}");
        }
    }
}
