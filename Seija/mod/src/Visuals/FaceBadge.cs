using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Nodes.Cards;
using SeijaKijin.Cards;

namespace SeijaKijin.Visuals;

/// <summary>The arrow on the top right corner of a two-faced card: up when it shows its Upright face, down when Reversed.</summary>
[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
internal static class FaceBadge
{
    private const string NodeName = "SeijaFaceBadge";

    private static void Postfix(NCard __instance)
    {
        if (__instance.Body is not { } body)
        {
            return;
        }

        TextureRect? badge = body.GetNodeOrNull<TextureRect>(NodeName);
        if (__instance.Model is not TwoFacedCard card)
        {
            badge?.Hide();
            return;
        }

        if (badge is null)
        {
            badge = new TextureRect
            {
                Name = NodeName,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = new Vector2(72, 72),
                Position = new Vector2(96, -238),
            };
            body.AddChild(badge);
        }

        badge.Texture = PreloadManager.Cache.GetTexture2D(ImagePath(card));
        badge.Show();
    }

    internal static string ImagePath(TwoFacedCard card) =>
        $"res://images/seija/face_{(card.ShowsReversed ? "reversed" : "upright")}{(card.IsContrary ? "_contrary" : "")}.png";
}
