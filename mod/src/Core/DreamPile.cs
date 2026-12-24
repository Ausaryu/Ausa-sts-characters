using BaseLib.Patches.Content;
using Godot;

namespace Doremi.Core;

/// <summary>Le Songe : pile de combat propre à Doremy. File d'attente : la première carte entrée se réveille la première.</summary>
public sealed class DreamPile : CustomPile
{
    [CustomEnum]
    public static PileType Dream;

    public DreamPile() : base(Dream)
    {
    }

    public override bool CardShouldBeVisible(CardModel card) => false;

    // Les cartes s'envolent vers le haut à gauche, au-dessus de la pioche.
    public override Vector2 GetTargetPosition(CardModel model, Vector2 viewportSize) => GetDefaultPosition(viewportSize);

    public override Vector2 GetDefaultPosition(Vector2 viewportSize) => new(viewportSize.X * 0.22f, viewportSize.Y * 0.35f);
}
