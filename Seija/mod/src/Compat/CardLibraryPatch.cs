using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;

namespace SeijaKijin.Compat;

/// <summary>The button that shows the cards of Seija in the card library, after the ones of the other characters.</summary>
[HarmonyPatch(typeof(NCardLibrary), nameof(NCardLibrary._Ready))]
internal static class CardLibraryPatch
{
    private static void Postfix(
        NCardLibrary __instance,
        NCardPoolFilter ____foolFilter,
        Dictionary<CharacterModel, NCardPoolFilter> ____cardPoolFilters,
        Dictionary<NCardPoolFilter, Func<CardModel, bool>> ____poolFilters)
    {
        Seija seija = ModelDb.Character<Seija>();
        NCardPoolFilter filter = PreloadManager.Cache
            .GetScene(SceneHelper.GetScenePath("screens/card_library/library_pool_toggle"))
            .Instantiate<NCardPoolFilter>(PackedScene.GenEditState.Disabled);
        filter.Name = "SeijaPool";
        TextureRect image = filter.GetNode<TextureRect>("Image");
        image.Material = (Material)____foolFilter.GetNode<TextureRect>("Image").Material.Duplicate();
        image.Texture = seija.IconTexture;
        image.GetNode<TextureRect>("Shadow").Texture = seija.IconTexture;

        Node filters = ____foolFilter.GetParent();
        filters.AddChild(filter);
        filters.MoveChild(filter, ____foolFilter.GetIndex() + 1);

        ____cardPoolFilters[seija] = filter;
        ____poolFilters[filter] = card => card.Pool is SeijaCardPool;
        filter.Connect(NCardPoolFilter.SignalName.Toggled, new Callable(__instance, "UpdateCardPoolFilter"));
        Traverse lastHovered = Traverse.Create(__instance).Field("_lastHoveredControl");
        filter.Connect(Control.SignalName.FocusEntered, Callable.From(() => lastHovered.SetValue(filter)));
    }
}
