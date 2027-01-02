using Godot;
using KasenIbaraki.Relics;

namespace KasenIbaraki.Visuals;

/// <summary>One animal beside Kasen and the badge above it. See <see cref="FightView"/>.</summary>
internal sealed class AnimalView
{
    /// <summary>The pictures are twice as large as in the fight.</summary>
    private const float PictureScale = 0.5f;
    private const float BadgeSize = 34;
    private const double ActLength = 0.5;

    private readonly KasenAnimal _animal;
    private readonly Sprite2D _body = new();
    private readonly Sprite2D _badge = new();
    private readonly float _phase = GD.Randf() * Mathf.Tau;
    private int _acts;
    private ulong _actsUntil;

    public AnimalView(KasenAnimal animal)
    {
        _animal = animal;
        _acts = animal.Acts;
        StandingHeight = FightView.Load($"{NameOf(animal)}_idle").GetHeight() * PictureScale;
        Root.AddChild(_body);
        Root.AddChild(_badge);
    }

    public Node2D Root { get; } = new();

    public float StandingHeight { get; }

    public static string NameOf(KasenAnimal animal) => animal.Id.Entry.ToLowerInvariant();

    /// <summary>The badge is above the animal, or larger and at its feet when they are stacked in a <paramref name="column"/>.</summary>
    public void Show(Vector2 feet, float size, bool column)
    {
        if (_animal.Acts > _acts && FightView.Pace > 0)
        {
            Leap();
        }

        _acts = _animal.Acts;
        bool isActing = Time.GetTicksMsec() < _actsUntil;
        string state = isActing ? "act" : _animal.IsTired ? "tired" : _animal.KasenLevel >= KasenBond.MaxLevel ? "up" : "idle";
        _body.Texture = FightView.Load($"{NameOf(_animal)}_{state}");
        _body.Offset = new Vector2(0, -_body.Texture.GetHeight() / 2f); // Every picture ends at the feet.
        _body.Scale = Vector2.One * PictureScale;

        _badge.Texture = FightView.Load(_animal.IsTired ? "badge_tired" : "badge_ready");
        float badge = column ? BadgeSize * 1.6f : BadgeSize;
        _badge.Scale = Vector2.One * badge / _badge.Texture.GetHeight();
        if (column)
        {
            _badge.Position = new Vector2(-80, -badge / 2);
        }
        else if (!isActing)
        {
            _badge.Position = new Vector2(0, -_body.Texture.GetHeight() * PictureScale - badge * 0.6f);
        }

        bool breathes = !_animal.IsTired && FightView.Pace > 0;
        Root.Position = feet + new Vector2(0, breathes ? 2.5f * Mathf.Sin(Time.GetTicksMsec() / 600f + _phase) - 2.5f : 0);
        Root.Scale = Vector2.One * size;
    }

    private void Leap()
    {
        double length = ActLength * FightView.Pace;
        _actsUntil = Time.GetTicksMsec() + (ulong)(1000 * length);
        Tween tween = _body.CreateTween();
        tween.TweenProperty(_body, "position", new Vector2(34, -16), length * 0.35).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(_body, "position", Vector2.Zero, length * 0.65);
    }
}
