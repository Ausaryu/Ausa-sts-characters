using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace Momiji.Core;

/// <summary>
/// Effets visuels de Momiji : lames, griffes, feuilles, pièces de shogi et bouclier (images de scripts/interface.py).
/// Chaque effet crée tout d'un coup, se nettoie seul et renvoie le délai avant l'impact, en secondes.
/// Purement visuel : aucun effet ne touche à la partie ni à ses générateurs aléatoires.
/// </summary>
public sealed class MapleVfx
{
    public static readonly Color Steel = new("FFF1E0"), Red = new("FF4A33"), Ember = new("FF9A45"), Gold = new("FFD27A"), Moon = new("B9DBFF"), Silver = new("DDE6F2"), Copper = new("F0995C");

    /// <summary>Voiles du décor.</summary>
    public static readonly Color Dusk = new(.2f, .03f, .02f, .7f), Night = new(.03f, .04f, .12f, .75f);

    private static readonly CanvasItemMaterial Light = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    private readonly Control _front, _back;
    private readonly float _speed;

    /// <summary>Centre et pieds de Momiji, puis des cibles.</summary>
    private Vector2 From { get; }
    private Vector2 Feet { get; }
    private IReadOnlyList<Vector2> Targets { get; }

    private Vector2 Screen => _front.GetViewportRect().Size;

    private MapleVfx(NCombatRoom room, NCreature caster, IReadOnlyList<Vector2> targets)
    {
        _front = room.CombatVfxContainer;
        _back = room.BackCombatVfxContainer;
        _speed = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 1.6f : 1f;
        From = caster.VfxSpawnPosition;
        Feet = caster.GetBottomOfHitbox();
        Targets = targets.Count > 0 ? targets : [From];
    }

    /// <summary>Lance un effet et renvoie l'attente avant l'impact. Rien en mode instantané ou sans écran de combat.</summary>
    public static float Start(Creature caster, IEnumerable<Creature> targets, Func<MapleVfx, float> effect)
    {
        try
        {
            if (NonInteractiveMode.IsActive || SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant
                || NCombatRoom.Instance is not { } room || room.GetCreatureNode(caster) is not { } node)
            {
                return 0f;
            }
            List<Vector2> points = targets.Select(t => room.GetCreatureNode(t)).OfType<NCreature>().Select(n => n.VfxSpawnPosition).ToList();
            MapleVfx fx = new(room, node, points);
            return effect(fx) / fx._speed;
        }
        catch (Exception e)
        {
            // Un effet raté ne doit jamais interrompre la partie.
            Log.Error($"[{MomijiMod.Id}] effect failed: {e.Message}");
            return 0f;
        }
    }

    /// <summary>Lance un effet et attend l'impact.</summary>
    public static async Task Play(Creature caster, IEnumerable<Creature> targets, Func<MapleVfx, float> effect)
    {
        float wait = Start(caster, targets, effect);
        if (wait > 0f)
        {
            await Cmd.Wait(wait);
        }
    }

    // ───────────── Briques ─────────────

    private static float Rand(float a, float b) => (float)GD.RandRange((double)a, b);
    private static Color Clear(Color c) => new(c.R, c.G, c.B, 0f);
    private static Vector2 Scatter(float x, float y) => new(Rand(-x, x), Rand(-y, y));

    private Tween Tween(Node node, float delay = 0f)
    {
        Tween tween = node.CreateTween();
        tween.SetSpeedScale(_speed);
        if (delay > 0f)
        {
            tween.TweenInterval(delay);
        }
        return tween;
    }

    /// <summary>Une image. Avec une couleur : forme lumineuse teintée, en addition.</summary>
    private Sprite2D Sprite(string name, Vector2 at, float scale = 1f, Color? glow = null, bool back = false) =>
        Place(ResourceLoader.Load<Texture2D>($"res://Momiji/images/vfx/{name}.png"), at, scale, glow, back);

    private Sprite2D Place(Texture2D texture, Vector2 at, float scale, Color? glow, bool back)
    {
        Sprite2D sprite = new() { Texture = texture, Scale = Vector2.One * scale, Modulate = glow ?? Colors.White, Material = glow == null ? null : Light };
        (back ? _back : _front).AddChild(sprite);
        sprite.GlobalPosition = at;
        return sprite;
    }

    /// <summary>Apparition puis disparition, supprimé à la fin.</summary>
    private void Fade(CanvasItem item, float delay, float fadeIn, float hold, float fadeOut)
    {
        Color color = item.Modulate;
        item.Modulate = Clear(color);
        Tween tween = Tween(item, delay);
        tween.TweenProperty(item, "modulate", color, fadeIn);
        tween.TweenInterval(hold);
        tween.TweenProperty(item, "modulate", Clear(color), fadeOut);
        tween.TweenCallback(Callable.From(item.QueueFree));
    }

    private void Grow(Node2D node, float delay, Vector2 from, Vector2 to, float time, Tween.TransitionType trans = Godot.Tween.TransitionType.Cubic)
    {
        node.Scale = from;
        Tween(node, delay).TweenProperty(node, "scale", to, time).SetEase(Godot.Tween.EaseType.Out).SetTrans(trans);
    }

    private void Move(Node2D node, float delay, Vector2 to, float time, Tween.EaseType ease = Godot.Tween.EaseType.Out) =>
        Tween(node, delay).TweenProperty(node, "global_position", to, time).SetEase(ease).SetTrans(Godot.Tween.TransitionType.Cubic);

    private void Shake(ShakeStrength strength, float delay) =>
        Tween(_front, delay).TweenCallback(Callable.From(() => NGame.Instance?.ScreenShake(strength, ShakeDuration.Short)));

    private void Flash(Vector2 at, float delay, Color color, float size = 1f)
    {
        Sprite2D light = Sprite("glow", at, size, color);
        Grow(light, delay, Vector2.One * size * .5f, Vector2.One * size * 1.3f, .22f);
        Fade(light, delay, .03f, .04f, .18f);
    }

    private void Wave(Vector2 at, float delay, Color color, float size = 1.2f, float time = .35f, float flat = 1f)
    {
        Sprite2D ring = Sprite("ring", at, .2f, color, flat < 1f);
        Grow(ring, delay, new Vector2(.2f, .2f * flat), new Vector2(size, size * flat), time);
        Fade(ring, delay, .03f, time * .3f, time * .7f);
    }

    /// <summary>Étincelles projetées en étoile.</summary>
    private void Sparks(Vector2 at, float delay, int count, float reach, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Rand(0f, Mathf.Tau);
            Vector2 way = Vector2.FromAngle(angle);
            Sprite2D spark = Sprite("streak", at + way * 20f, .3f, color);
            spark.Rotation = angle;
            spark.Scale = new Vector2(Rand(.15f, .4f), .5f);
            Move(spark, delay, at + way * reach * Rand(.6f, 1.1f), .3f);
            Fade(spark, delay, .02f, .08f, .2f);
        }
    }

    /// <summary>Feuilles d'érable qui jaillissent puis retombent en tournoyant.</summary>
    private void Leaves(Vector2 at, float delay, int count, float reach, Vector2? wind = null)
    {
        for (int i = 0; i < count; i++)
        {
            Sprite2D leaf = Sprite("leaf", at, Rand(.22f, .5f));
            leaf.RotationDegrees = Rand(0f, 360f);
            Vector2 burst = at + Vector2.FromAngle(Rand(0f, Mathf.Tau)) * reach * Rand(.4f, 1f), end = burst + (wind ?? Vector2.Zero) + new Vector2(Rand(-20f, 50f), Rand(40f, 100f));
            float time = Rand(.55f, .85f), spin = Rand(-360f, 360f), first = leaf.RotationDegrees;
            Fade(leaf, delay, .03f, time * .55f, time * .4f);
            Tween(leaf, delay).TweenMethod(Callable.From<float>(t =>
            {
                float s = 1f - (1f - t) * (1f - t);
                leaf.GlobalPosition = at.Lerp(burst, s).Lerp(end, t * t);
                leaf.RotationDegrees = first + spin * t;
            }), 0f, 1f, time);
        }
    }

    private void Impact(Vector2 at, float delay, float power, Color color)
    {
        Flash(at, delay, color, .8f + power * .5f);
        Sparks(at, delay, (int)(4 + power * 4), 110f + power * 50f, color);
        if (power >= 1.4f)
        {
            Wave(at, delay, color, power * .9f);
            Shake(power >= 2f ? ShakeStrength.Medium : ShakeStrength.Weak, delay);
        }
    }

    /// <summary>Assombrit ou colore le décor, derrière les personnages.</summary>
    private void Veil(Color color, float hold)
    {
        ColorRect veil = new() { Color = Colors.White, Modulate = color, MouseFilter = Control.MouseFilterEnum.Ignore };
        _back.AddChild(veil);
        veil.Size = Screen * 1.3f;
        veil.GlobalPosition = -Screen * .15f;
        Fade(veil, 0f, .15f, hold, .4f);
    }

    // ───────────── Coups ─────────────

    /// <summary>Taille d'épée sur chaque cible, avec quelques feuilles.</summary>
    public float Slash(float size = 1f, float power = 1f, Color? tint = null, float? angle = null)
    {
        Color color = tint ?? Steel;
        foreach (Vector2 target in Targets)
        {
            Vector2 at = target + Scatter(18f, 22f);
            float turn = angle ?? Rand(-50f, 40f);
            foreach ((Color shade, float scale, float late) in new[] { (tint ?? Red, 1.15f, .03f), (color, 1f, 0f) })
            {
                Sprite2D blade = Sprite("slash", at, size, shade);
                blade.RotationDegrees = turn - 14f;
                blade.FlipH = Mathf.Abs(turn) > 90f;
                Grow(blade, late, new Vector2(.35f, .7f) * size * scale, new Vector2(1f, .9f) * size * scale, .12f);
                Tween(blade, late).TweenProperty(blade, "rotation_degrees", turn + 12f, .2f);
                Fade(blade, late, .02f, .07f, .16f);
            }
            Impact(at, .04f, power, color);
            Leaves(at, .04f, (int)(3 + power * 2), 90f * size);
        }
        return .04f;
    }

    /// <summary>Deux tailles croisées.</summary>
    public float Cross(float size = 1.1f, float power = 1.4f, Color? tint = null)
    {
        Slash(size, .6f, tint, -38f);
        return Slash(size, power, tint, 38f);
    }

    /// <summary>Coup d'estoc : trait de lumière depuis Momiji.</summary>
    public float Thrust(float power = 1f, Color? tint = null)
    {
        Color color = tint ?? Steel;
        foreach (Vector2 target in Targets)
        {
            Vector2 way = target - From;
            Sprite2D line = Sprite("streak", From + way * .55f, 1f, color);
            line.Rotation = way.Angle();
            float length = way.Length() / 320f;
            Grow(line, 0f, new Vector2(length * .3f, 1.6f), new Vector2(length * 1.05f, 1f), .1f);
            Fade(line, 0f, .02f, .06f, .16f);
            Impact(target, .05f, power, color);
        }
        return .05f;
    }

    /// <summary>Griffes de loup.</summary>
    public float Claws(float size = 1f, float power = 1.2f, Color? tint = null)
    {
        Color color = tint ?? Red;
        foreach (Vector2 target in Targets)
        {
            Sprite2D claws = Sprite("claws", target, size, color);
            Grow(claws, 0f, new Vector2(.6f, .3f) * size, new Vector2(1.05f, 1.05f) * size, .1f);
            Fade(claws, 0f, .02f, .12f, .2f);
            Impact(target, .05f, power, color);
        }
        return .05f;
    }

    /// <summary>Coup de bouclier.</summary>
    public float Bash(float power = 1.5f)
    {
        foreach (Vector2 target in Targets)
        {
            Sprite2D shield = Sprite("shield", target + new Vector2(-190f, 0f), .55f);
            Move(shield, 0f, target + new Vector2(-30f, 0f), .1f, Godot.Tween.EaseType.In);
            Fade(shield, 0f, .03f, .16f, .15f);
            Impact(target, .1f, power, Ember);
        }
        return .1f;
    }

    /// <summary>Grand balayage qui traverse toutes les cibles.</summary>
    public float Sweep(float size = 1.4f, float power = 1f, Color? tint = null)
    {
        Slash(size, power, tint, Rand(-12f, 6f));
        foreach (Vector2 target in Targets)
        {
            Leaves(target, .02f, 5, 110f, new Vector2(160f, -20f));
        }
        return .04f;
    }

    /// <summary>Flammes et feuilles ardentes.</summary>
    public float Blaze(float size = 1.4f, float power = 1.6f)
    {
        foreach (Vector2 target in Targets)
        {
            Flash(target, 0f, Red, 2.2f * size);
            Leaves(target, 0f, 12, 150f * size, new Vector2(40f, -190f));
        }
        return Slash(size, power, Ember);
    }

    // ───────────── Élans et compétences ─────────────

    /// <summary>Une pièce de shogi s'abat sur chaque cible, ou devant Momiji.</summary>
    public float Slam(float size = 1f, float power = 1.4f, bool promoted = false, Color? tint = null)
    {
        const float fall = .2f;
        foreach (Vector2 target in Targets)
        {
            Vector2 end = target == From ? Feet + new Vector2(150f, -60f) : target;
            Sprite2D piece = Sprite(promoted ? "promoted" : "piece", end + new Vector2(-60f, -420f), size);
            piece.RotationDegrees = -35f;
            Move(piece, 0f, end, fall, Godot.Tween.EaseType.In);
            Tween(piece).TweenProperty(piece, "rotation_degrees", 0f, fall);
            Fade(piece, 0f, .04f, fall + .2f, .25f);
            Impact(end, fall, power, tint ?? Gold);
            Wave(end + new Vector2(0f, 70f * size), fall, tint ?? Gold, 1.3f * size, .35f, .35f);
        }
        return fall;
    }

    /// <summary>Pièces qui se dressent autour de Momiji.</summary>
    public float Board(int count = 3, bool promoted = false, Color? tint = null, float size = .7f)
    {
        for (int i = 0; i < count; i++)
        {
            float delay = i * .06f;
            Vector2 at = From + new Vector2((i - (count - 1) / 2f) * 105f, -190f - 26f * Mathf.Sin(Mathf.Pi * (i + .5f) / count));
            Flash(at, delay, tint ?? Gold, .9f);
            Sprite2D piece = Sprite(promoted ? "promoted" : "piece", at + new Vector2(0f, 40f), size);
            Grow(piece, delay, new Vector2(.1f, 1f) * size, Vector2.One * size, .25f, Godot.Tween.TransitionType.Back);
            Move(piece, delay, at, .25f);
            Fade(piece, delay, .05f, .4f, .25f);
        }
        return .16f;
    }

    /// <summary>Une Pièce est promue : elle se retourne et révèle la feuille.</summary>
    public float Promote()
    {
        Vector2 at = From + new Vector2(0f, -210f);
        Sprite2D front = Sprite("piece", at, 1f), back = Sprite("promoted", at, 1f);
        Grow(front, 0f, Vector2.One, new Vector2(0f, 1.1f), .16f);
        Fade(front, 0f, .04f, .1f, .03f);
        Grow(back, .16f, new Vector2(0f, 1.1f), Vector2.One, .2f, Godot.Tween.TransitionType.Back);
        Fade(back, .16f, .01f, .5f, .3f);
        Flash(at, .16f, Gold, 1.8f);
        Wave(at, .16f, Gold, 1f);
        Leaves(at, .16f, 9, 120f);
        return 0f;
    }

    /// <summary>Le bouclier se lève devant Momiji.</summary>
    public float Shield(float size = 1f, Color? tint = null, int extra = 0)
    {
        Color color = tint ?? Ember;
        Vector2 at = From + new Vector2(70f, 5f);
        for (int i = extra; i >= 0; i--)
        {
            float delay = i * .06f, scale = size * (.6f - i * .08f);
            Sprite2D shield = Sprite("shield", at + new Vector2(i * 62f, i * 8f), scale);
            shield.Modulate = new Color(1f, 1f, 1f, .92f);
            Grow(shield, delay, Vector2.One * scale * .5f, Vector2.One * scale, .2f, Godot.Tween.TransitionType.Back);
            Fade(shield, delay, .05f, .32f, .22f);
        }
        Flash(at, .08f, color, 1.6f * size);
        Wave(at, .1f, color, 1.15f * size);
        return .12f;
    }

    /// <summary>Riposte : éclat sur le bouclier, puis taille sur chaque attaquant.</summary>
    public float Riposte()
    {
        Flash(From + new Vector2(60f, 0f), 0f, Gold, 1.3f);
        Sparks(From + new Vector2(60f, 0f), 0f, 6, 120f, Gold);
        return Slash(1f, 1.1f, Gold, -30f);
    }

    /// <summary>Regard perçant au-dessus de Momiji et balayage de l'horizon.</summary>
    public float Watch(Color? tint = null, float size = 1f)
    {
        Color color = tint ?? Ember;
        Vector2 at = From + new Vector2(0f, -200f);
        Sprite2D eye = Sprite("eye", at, size, color);
        Grow(eye, 0f, new Vector2(size, .05f), Vector2.One * size, .16f);
        Fade(eye, 0f, .04f, .42f, .25f);
        Flash(at, .06f, color, 1.5f * size);
        Sprite2D line = Sprite("streak", at, 1f, color);
        Grow(line, .05f, new Vector2(.5f, .8f), new Vector2(3.4f * size, .4f), .4f);
        Fade(line, .05f, .04f, .15f, .3f);
        return .14f;
    }

    /// <summary>Traces de pattes qui mènent à la cible, puis l'odeur du sang.</summary>
    public float Track(int steps = 5, Color? tint = null)
    {
        Color color = tint ?? Red;
        const float each = .045f;
        foreach (Vector2 target in Targets)
        {
            Vector2 a = Feet + new Vector2(70f, 0f), b = new(target.X - 40f, Feet.Y);
            for (int i = 0; i < steps; i++)
            {
                Sprite2D paw = Sprite("paw", a.Lerp(b, (i + .5f) / steps) + new Vector2(0f, i % 2 == 0 ? -14f : 14f), .55f, color);
                paw.RotationDegrees = 90f;
                Grow(paw, i * each, new Vector2(.6f, .9f), new Vector2(.4f, .6f), .12f);
                Fade(paw, i * each, .03f, .3f, .3f);
            }
            float end = steps * each;
            Sprite2D mark = Sprite("paw", target, 1.3f, color);
            Grow(mark, end, Vector2.One * 2f, Vector2.One * 1.2f, .16f);
            Fade(mark, end, .04f, .25f, .3f);
            Flash(target, end, color, 1.6f);
        }
        return steps * each;
    }

    /// <summary>Hurlement ou cor : ondes qui partent de Momiji.</summary>
    public float Howl(Color? tint = null, int waves = 3)
    {
        Color color = tint ?? Ember;
        for (int i = 0; i < waves; i++)
        {
            Wave(From + new Vector2(20f, -70f), i * .1f, color, 2.6f, .55f);
        }
        foreach (Vector2 target in Targets.Where(t => t != From))
        {
            Flash(target, .3f, color, 1.4f);
        }
        Leaves(From, 0f, 8, 170f);
        return .22f;
    }

    /// <summary>Tourbillon de feuilles autour de Momiji.</summary>
    public float Gust(int count = 12, Color? tint = null)
    {
        for (int i = 0; i < count; i++)
        {
            Sprite2D leaf = Sprite("leaf", From, Rand(.3f, .55f));
            float start = i * Mathf.Tau / count, reach = Rand(110f, 190f), lift = Rand(-60f, 90f);
            Tween(leaf).TweenMethod(Callable.From<float>(t =>
            {
                float angle = start + t * 4.6f;
                leaf.GlobalPosition = From + new Vector2(Mathf.Cos(angle) * reach * (.6f + t * .6f), Mathf.Sin(angle) * 45f + lift - t * 120f);
                leaf.RotationDegrees = t * 420f + start * 57f;
            }), 0f, 1f, .8f);
            Fade(leaf, 0f, .08f, .45f, .26f);
        }
        Wave(Feet, 0f, tint ?? Ember, 1.5f, .4f, .3f);
        return .14f;
    }

    /// <summary>Joue un effet sous un décor changé.</summary>
    public float In(Color veil, Func<MapleVfx, float> effect, float hold = .5f)
    {
        Veil(veil, hold);
        return effect(this);
    }

    /// <summary>Pouvoir : sa grande icône s'élève au-dessus de Momiji.</summary>
    public float Emblem(string icon, bool grand)
    {
        if (grand)
        {
            Veil(Dusk, .7f);
            Howl(Red, 3);
        }
        Gust(grand ? 16 : 8);
        Vector2 at = From + new Vector2(0f, -190f);
        Flash(at, .05f, Ember, grand ? 2.6f : 1.8f);
        if (ResourceLoader.Exists(icon))
        {
            float size = grand ? .85f : .6f;
            Sprite2D emblem = Place(ResourceLoader.Load<Texture2D>(icon), at + new Vector2(0f, 70f), size, null, false);
            Grow(emblem, 0f, Vector2.One * size * .3f, Vector2.One * size, .3f, Godot.Tween.TransitionType.Back);
            Move(emblem, 0f, at, .35f);
            Fade(emblem, 0f, .06f, .5f, .3f);
        }
        return .2f;
    }
}
