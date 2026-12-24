using BaseLib.Patches.UI;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;

namespace Doremi.Core;

/// <summary>
/// Bouton du Songe, à gauche au-dessus de l'énergie : nombre de cartes, et la pile entière au clic, dans l'ordre des réveils.
/// Toujours là pour Doremy ; pour un autre personnage, seulement s'il a des cartes dans le Songe.
/// </summary>
public static class DreamPileButton
{
    public const string NodeName = "DoremiDreamscape";
    private const float Side = 96f;

    public static void Register() => ExtraCombatUi.RegisterCombatUiElement((ui, player, _) => Create(ui, player), ExtraCombatUi.CombatUiPositioning.Left);

    private static Control? Create(NCombatUi ui, Player player)
    {
        CardPile pile = DreamPile.Dream.GetPile(player);
        TextureButton button = new()
        {
            Name = NodeName,
            TextureNormal = ResourceLoader.Load<Texture2D>("res://Doremi/images/powers/big/dreamscape_power.png"),
            IgnoreTextureSize = true,
            StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = Vector2.One * Side,
            Size = Vector2.One * Side,
            PivotOffset = Vector2.One * Side / 2f,
            FocusMode = Control.FocusModeEnum.None,
        };
        // Même pastille de nombre que la pioche du jeu.
        Control badge = (Control)ui.DrawPile.GetNode("CountContainer").Duplicate();
        MegaLabel count = badge.GetNode<MegaLabel>("Count");
        button.AddChild(badge);

        void Refresh()
        {
            count.SetTextAutoSize(pile.Cards.Count.ToString());
            button.Visible = player.Character is DoremySweet || !pile.IsEmpty;
        }

        void Scale(float to) => button.CreateTween().TweenProperty(button, "scale", Vector2.One * to, 0.1);

        void Ended(MegaCrit.Sts2.Core.Rooms.CombatRoom _) => button.Visible = false;

        button.Ready += Refresh;
        pile.ContentsChanged += Refresh;
        CombatManager.Instance.CombatEnded += Ended;
        button.TreeExiting += () =>
        {
            pile.ContentsChanged -= Refresh;
            CombatManager.Instance.CombatEnded -= Ended;
            NHoverTipSet.Remove(button);
        };
        button.MouseEntered += () =>
        {
            Scale(1.15f);
            if (NHoverTipSet.CreateAndShow(button, pile.IsEmpty ? Tips.Text("DREAMSCAPE_EMPTY") : Tips.Text("DREAMSCAPE")) is { } tip)
            {
                tip.GlobalPosition = button.GlobalPosition + new Vector2(Side + 16f, -40f);
            }
        };
        button.MouseExited += () =>
        {
            Scale(1f);
            NHoverTipSet.Remove(button);
        };
        button.Pressed += () => Toggle(ui, pile);
        ui.AddChild(button);
        return button;
    }

    private static void Toggle(NCombatUi ui, CardPile pile)
    {
        if (NCapstoneContainer.Instance?.CurrentCapstoneScreen is NCardPileScreen open && open.Pile == pile)
        {
            NCapstoneContainer.Instance.Close();
        }
        // Même règle que la pioche : fermé pendant un choix de cartes.
        else if (!pile.IsEmpty && ui.DrawPile.IsEnabled && CombatManager.Instance.IsInProgress)
        {
            NTargetManager targeting = NTargetManager.Instance;
            if (targeting.IsInSelection)
            {
                targeting.CancelTargeting();
            }
            NCardPileScreen.ShowScreen(pile, []);
        }
    }
}
