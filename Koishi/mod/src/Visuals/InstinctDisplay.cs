using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Visuals;

/// <summary>An Unconscious card shows its cost in Instinct where the others show their energy, in another color.</summary>
[HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
internal static class InstinctCostPatch
{
    internal static readonly Color Tint = new("d98cff");

    private static void Postfix(NCard __instance, MegaLabel ____energyLabel, TextureRect ____energyIcon, TextureRect ____unplayableEnergyIcon)
    {
        // Card nodes are reused: the color goes back to normal for the next model.
        ____energyIcon.SelfModulate = Colors.White;
        if (__instance.Visibility != ModelVisibility.Visible || __instance.Model is not { } card || !Instinct.IsUnconscious(card))
        {
            return;
        }

        int baseCost = (card as UnconsciousCard)?.InstinctCost ?? 0;
        int cost = card is { IsMutable: true, Pile.Type: PileType.Hand }
            ? Instinct.Forecast(card.Owner).Find(forecast => forecast.Card == card)?.Cost ?? baseCost
            : baseCost;
        ____energyLabel.SetTextAutoSize(card is UnconsciousCard { HasInstinctCostX: true } && cost > 0 ? "X" : cost.ToString());
        ____energyLabel.AddThemeColorOverride(ThemeConstants.Label.FontColor, cost < baseCost ? StsColors.green : StsColors.cream);
        ____energyIcon.Visible = true;
        ____energyIcon.SelfModulate = Tint;
        ____unplayableEnergyIcon.Visible = false;
    }
}

/// <summary>The texts of the Unconscious cards say what they are. An ordinary card which became one says it too.</summary>
[HarmonyPatch]
internal static class AddedKeywordPatch
{
    private static MethodBase TargetMethod() =>
        AccessTools.GetDeclaredMethods(typeof(CardModel))
            .Single(method => method.Name == nameof(CardModel.GetDescriptionForPile) && method.GetParameters().Length == 3);

    private static void Postfix(CardModel __instance, ref string __result)
    {
        if (__instance is not UnconsciousCard && Instinct.IsUnconscious(__instance))
        {
            // As the game writes its own keywords on a card.
            string title = new LocString("card_keywords", $"{(int)Instinct.Unconscious}.title").GetFormattedText();
            __result = $"[gold]{title}[/gold]{new LocString("card_keywords", "PERIOD").GetRawText()}\n{__result}";
        }
    }
}

/// <summary>The cards that would play themselves if the turn ended now glow in gold.</summary>
[HarmonyPatch(typeof(NHandCardHolder), nameof(NHandCardHolder.UpdateCard))]
internal static class PlannedCardPatch
{
    private static void Postfix(NHandCardHolder __instance)
    {
        if (__instance.CardNode is { Model: { Owner.PlayerCombatState.Phase: PlayerTurnPhase.Play } card } node
            && Instinct.Forecast(card.Owner).Exists(forecast => forecast.Card == card && forecast.Plays))
        {
            node.CardHighlight.AnimShow();
            node.CardHighlight.Modulate = NCardHighlight.gold;
        }
    }
}

/// <summary>The Instinct the turn would end with, above the energy it comes from.</summary>
[HarmonyPatch(typeof(NEnergyCounter), "RefreshLabel")]
internal static class ExpectedInstinctPatch
{
    internal const string NodeName = "KoishiInstinct";

    private static void Postfix(NEnergyCounter __instance, Player ____player, MegaLabel ____label)
    {
        if (____player.Character is not Koishi)
        {
            return;
        }

        if (__instance.GetNodeOrNull<Label>(NodeName) is not { } label)
        {
            label = new Label
            {
                Name = NodeName,
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = new Vector2(220, 36),
                Position = new Vector2(__instance.Size.X / 2 - 110, -40),
            };
            label.AddThemeFontOverride("font", ____label.GetThemeFont("font"));
            label.AddThemeFontSizeOverride("font_size", 26);
            label.AddThemeColorOverride("font_color", InstinctCostPatch.Tint);
            label.AddThemeColorOverride("font_outline_color", ____player.Character.EnergyLabelOutlineColor);
            label.AddThemeConstantOverride("outline_size", 12);
            __instance.AddChild(label);
        }

        // The sequence has taken the energy: what is left of it no longer tells the Instinct.
        label.Visible = ____player.PlayerCombatState!.Phase != PlayerTurnPhase.AutoPostPlay;
        LocString text = new("static_hover_tips", "KOISHI_INSTINCT.expected");
        text.Add("Instinct", Instinct.Expected(____player));
        label.Text = text.GetFormattedText();
    }
}
