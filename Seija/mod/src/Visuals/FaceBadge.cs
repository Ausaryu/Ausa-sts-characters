using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Nodes.Cards;
using SeijaKijin.Cards;

namespace SeijaKijin.Visuals;

/// <summary>The arrow under the cost of a two-faced card, where the next card of the hand does not cover it: up when it shows its Upright face, down when Reversed.</summary>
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
                Size = new Vector2(60, 60),
                Position = new Vector2(-178, -138),
            };
            body.AddChild(badge);
        }

        badge.Texture = PreloadManager.Cache.GetTexture2D(ImagePath(card));
        badge.Show();
    }

    internal static string ImagePath(TwoFacedCard card) =>
        $"res://images/seija/face_{(card.ShowsReversed ? "reversed" : "upright")}{(card.IsContrary ? "_contrary" : "")}.png";
}
