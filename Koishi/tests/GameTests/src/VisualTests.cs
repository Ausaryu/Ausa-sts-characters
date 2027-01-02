using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using Godot;
using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.PotionLab;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Settings;

namespace KoishiTest;

/// <summary>Écran de sélection, Instinct en combat, marchand, feu de camp et fin de partie. Avec SHOTS=1, des captures à relire.</summary>
public static class VisualTests
{
    public static async Task Run()
    {
        await Step("relic collection", RelicPages);
        await Step("potion lab", PotionPages);
        await Step("character select", CharacterSelect);
        await Bench.StartRun();
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        await Step("own assets", OwnAssets);
        await Step("fight left with the drawn hand", Bench.Fight);
        await Step("shop", () => Room(RoomType.Shop, MapPointType.Shop, "shop"));
        await Step("rest site", () => Room(RoomType.RestSite, MapPointType.RestSite, "rest_site"));
        await Step("next to the Ironclad at the rest site", Camp);
        // En dernier : Bench.Clear retire des cartes affichées, et le jeu s'en plaint quand on quitte ensuite ce combat (vu aussi avec des Frappes).
        await Step("combat", Combat);
        await Step("cost computed on the card", ComputedCost);
        await Step("choice in the hand", Choice);
        await Step("longest texts in French", LongestTexts);
        await Step("ancient cards", Ancients);
        await Step("power icons", PowerIcons);
        await Step("map", Map);
        await Step("card trail", CardTrail);
        await Step("next to the Ironclad and the Silent", Lineup);
        await Step("multiplayer hands", Hands);
        // Après elle, la partie est finie.
        await Step("death", Death);
    }

    /// <summary>Une carte jouée qui part vers la défausse, captée pendant son vol.</summary>
    private static async Task CardTrail()
    {
        await Bench.Fight();
        await Bench.Clear(3);
        await Bench.Settle();
        CardModel card = await Bench.Give<DefendKoishi>(PileType.Hand);
        await Task.Delay(800);
        Report.Check("card played", card.TryManualPlay(null));
        await Bench.WaitUntil(() => UiHelper.FindAll<NCardTrailVfx>(NGame.Instance!).Count > 0, 10, "card trail");
        NCardTrailVfx trail = UiHelper.FindAll<NCardTrailVfx>(NGame.Instance!)[0];
        Report.Check("the trail is Koishi's", trail.SceneFilePath.EndsWith("card_trail_koishi.tscn"), trail.SceneFilePath);
        for (int i = 1; i <= 5; i++)
        {
            await Task.Delay(50);
            await Shot("trail" + i);
        }
        await Bench.Settle();
    }

    /// <summary>Taille, ligne de sol et ombre : Koishi entre deux personnages du jeu.</summary>
    private static async Task Lineup()
    {
        NCreatureVisuals own = NCombatRoom.Instance!.GetCreatureNode(Bench.Hero)!.Visuals;
        CharacterModel[] others = [ModelDb.Character<Ironclad>(), ModelDb.Character<Silent>()];
        List<NCreatureVisuals> shown = [];
        for (int i = 0; i < others.Length; i++)
        {
            NCreatureVisuals other = others[i].CreateVisuals();
            own.GetParent().AddChild(other);
            other.Position = own.Position + new Vector2(i == 0 ? -250 : 250, 0);
            shown.Add(other);
            Report.Info($"{others[i].Id.Entry} bounds {other.Bounds.Size}");
        }
        Report.Info($"Koishi bounds {own.Bounds.Size}");
        await Task.Delay(600);
        await Shot("lineup");
        shown.ForEach(node => node.QueueFree());
    }

    /// <summary>L'Ironclad sur l'autre rondin, à la place du deuxième joueur, pour comparer les tailles.</summary>
    private static async Task Camp()
    {
        NRestSiteRoom room = NRestSiteRoom.Instance!;
        NRestSiteCharacter other = ResourceLoader.Load<PackedScene>(ModelDb.Character<Ironclad>().RestSiteAnimPath).Instantiate<NRestSiteCharacter>();
        HarmonyLib.AccessTools.Property(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter.Player)).SetValue(other, Bench.Me);
        room.GetNode<Control>("BgContainer/Character_2").AddChild(other);
        other.FlipX();
        foreach (NRestSiteCharacter one in new[] { room.Characters[0], other })
        {
            Report.Info($"{one.Name} hitbox {one.Hitbox.Position} {one.Hitbox.Size}, on screen {one.Hitbox.GetGlobalRect()}");
        }
        await Task.Delay(800);
        await Shot("rest_site_pair");
        other.QueueFree();
    }

    /// <summary>Les mains du coffre partagé en multijoueur, à leur taille dans le jeu.</summary>
    private static async Task Hands()
    {
        CanvasLayer layer = new() { Layer = 100 };
        NGame.Instance!.AddChild(layer);
        layer.AddChild(new ColorRect { Color = new Color(0.25f, 0.25f, 0.3f), Size = new Vector2(1920, 1080) });
        try
        {
            CharacterModel[] characters = [ModelDb.Character<KoishiCharacter>(), ModelDb.Character<Ironclad>()];
            for (int i = 0; i < characters.Length; i++)
            {
                Texture2D[] arms = [characters[i].ArmPointingTexture, characters[i].ArmRockTexture, characters[i].ArmPaperTexture, characters[i].ArmScissorsTexture];
                for (int j = 0; j < arms.Length; j++)
                {
                    layer.AddChild(new TextureRect { Texture = arms[j], Position = new Vector2(20 + 235 * (4 * i + j), 100), Scale = Vector2.One * 0.7f });
                }
            }
            await Task.Delay(300);
            await Shot("hands");
        }
        finally
        {
            layer.QueueFree();
        }
    }

    private static async Task Death()
    {
        Task kill = CreatureCmd.Kill(Bench.Hero);
        await Task.Delay(700);
        await Shot("death1");
        await Task.Delay(900);
        await Shot("death2");
        await Bench.WaitUntil(() => NOverlayStack.Instance?.Peek() is NGameOverScreen, 20, "defeat screen");
        await Task.Delay(2500);
        await Shot("defeat");
        await kill.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private static Task RelicPages()
    {
        List<RelicModel> own = ModelDb.RelicPool<KoishiRelicPool>().AllRelics.ToList();
        own.ForEach(SaveManager.Instance.MarkRelicAsSeen);
        return Pages<NRelicCollection, NRelicCollectionEntry>("relics", own.Count, entry => own.Any(relic => relic.Id == entry.relic.Id));
    }

    private static Task PotionPages()
    {
        List<PotionModel> own = ModelDb.PotionPool<KoishiPotionPool>().AllPotions.ToList();
        own.ForEach(SaveManager.Instance.MarkPotionAsSeen);
        return Pages<NPotionLab, NLabPotionHolder>("potions", own.Count,
            holder => UiHelper.FindAll<NPotion>(holder).Any(node => own.Any(potion => potion.Id == node.Model.Id)));
    }

    /// <summary>Une page du recueil du menu principal, captée à la hauteur de chaque rangée où se trouve un objet de Koishi.</summary>
    private static async Task Pages<TScreen, TEntry>(string name, int expected, Func<TEntry, bool> own) where TScreen : NSubmenu where TEntry : Control
    {
        NMainMenuSubmenuStack stack = NGame.Instance!.MainMenu!.SubmenuStack;
        TScreen screen = stack.PushSubmenuType<TScreen>();
        await Bench.WaitUntil(() => UiHelper.FindAll<TEntry>(screen).Count(own) >= expected, 15, name + " loaded");
        await Task.Delay(1000);
        NScrollableContainer scroll = screen.GetNode<NScrollableContainer>("%ScreenContents");
        System.Reflection.FieldInfo target = HarmonyLib.AccessTools.Field(typeof(NScrollableContainer), "_targetDragPosY");
        float scrolled = 0;
        int shot = 0;
        List<float> rows = UiHelper.FindAll<TEntry>(screen).Where(own).Select(entry => entry.GlobalPosition.Y).Distinct().Order().ToList();
        for (int i = 0; i < rows.Count; i++)
        {
            if (shot > 0 && rows[i] + scrolled < 900)
            {
                continue;   // Déjà sur la capture précédente.
            }
            scrolled = Math.Min(0, 300 - rows[i]);
            target.SetValue(scroll, scrolled);
            await Task.Delay(1200);
            await Shot($"{name}{++shot}");
        }
        Report.Check($"{name}: all of Koishi's shown", UiHelper.FindAll<TEntry>(screen).Count(own) == expected, $"{rows.Count} rows, {shot} shots");
        stack.Pop();
        await Task.Delay(500);
    }

    /// <summary>Les deux anciennes, puis les mêmes améliorées, en grand.</summary>
    private static async Task Ancients()
    {
        CanvasLayer layer = new() { Layer = 100 };
        NGame.Instance!.AddChild(layer);
        layer.AddChild(new ColorRect { Color = new Color(0.25f, 0.25f, 0.3f), Size = new Vector2(1920, 1080) });
        try
        {
            CardModel[] ancients = [ModelDb.Card<KoishiRoseOfTheDeep>(), ModelDb.Card<KoishiUnconsciousForm>()];
            for (int i = 0; i < 4; i++)
            {
                CardModel card = Bench.Combat.CreateCard(ancients[i % 2], Bench.Me);
                if (i > 1)
                {
                    CardCmd.Upgrade(card);
                }
                NCard node = NCard.Create(card)!;
                layer.AddChild(node);
                node.Position = new Vector2(270 + 460 * i, 540);
                node.Scale = Vector2.One * 1.4f;
                node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            }
            await Task.Delay(500);
            await Shot("ancients");
        }
        finally
        {
            layer.QueueFree();
        }
    }

    /// <summary>Tous les pouvoirs du mod à la fois sous Koishi, et les deux anciennes dans la main.</summary>
    private static async Task PowerIcons()
    {
        await Bench.Clear(3);
        await Bench.Give<KoishiRoseOfTheDeep>(PileType.Hand);
        await Bench.Give<KoishiUnconsciousForm>(PileType.Hand);
        List<PowerModel> powers = ModelDb.AllPowers.Where(power => power.GetType().Assembly == typeof(KoishiCharacter).Assembly).ToList();
        foreach (PowerModel power in powers)
        {
            await PowerCmd.Apply(Bench.Ctx, power.ToMutable(), Bench.Hero, 2, Bench.Hero, null);
        }
        await Bench.Settle();
        await Task.Delay(2500);
        Report.Info($"{powers.Count} powers applied, {Bench.Hero.Powers.Count} on Koishi");
        await Shot("powers");
    }

    private static async Task Map()
    {
        NMapScreen.Instance!.Open();
        // Le bandeau de l'acte cache la carte pendant quelques secondes.
        await Task.Delay(5000);
        NMapScreen.Instance.InitMarker(Bench.Run.Map.StartingMapPoint.coord);
        await Task.Delay(1200);
        await Shot("map");
        NMapScreen.Instance.Close();
    }

    /// <summary>Les cartes de la main telles qu'affichées, de gauche à droite.</summary>
    public static List<CardModel> ShownHand() => NPlayerHand.Instance!.ActiveHolders.Select(holder => holder.CardNode!.Model!).ToList();

    private static async Task CharacterSelect()
    {
        NMainMenu menu = NGame.Instance!.MainMenu!;
        NCharacterSelectScreen screen = menu.SubmenuStack.GetSubmenuType<NCharacterSelectScreen>();
        screen.InitializeSingleplayer();
        menu.SubmenuStack.Push(screen);
        await Task.Delay(500);
        NCharacterSelectButton button = UiHelper.FindAll<NCharacterSelectButton>(screen).First(b => b.Character is KoishiCharacter);
        if (button.IsLocked)
        {
            await Shot("locked");
        }
        button.UnlockIfPossible();
        Report.Check("Koishi is selectable", !button.IsLocked);
        button.Select();
        await Task.Delay(1500);
        List<TextureRect> art = UiHelper.FindAll<TextureRect>(screen).Where(r => r.IsVisibleInTree() && r.Texture?.ResourcePath.StartsWith("res://images/koishi/") == true && r.Size.X > 1000).ToList();
        Report.Check("character select: Koishi's background shown", art.Count > 0, string.Join(", ", art.Select(r => $"{r.Texture.ResourcePath} {r.Size}")));
        await Shot("select");
    }

    private static Task OwnAssets()
    {
        KoishiCharacter c = ModelDb.Character<KoishiCharacter>();
        List<string> missing = c.AssetPaths.Concat(c.AssetPathsCharacterSelect).Append(c.CardPool.EnergyIconPath).Distinct().Where(p => !ResourceLoader.Exists(p)).ToList();
        Report.Check("character assets exist", missing.Count == 0, string.Join(", ", missing));
        string[] scenes = [c.TrailPath, c.EnergyCounterPath, c.MerchantAnimPath, c.RestSiteAnimPath, (string)HarmonyLib.AccessTools.Property(typeof(CharacterModel), "VisualsPath").GetValue(c)!];
        Report.Check("scenes are her own", scenes.All(path => path.Contains("koishi")), string.Join(", ", scenes));
        return Task.CompletedTask;
    }

    private static async Task Combat()
    {
        await Bench.Fight();
        await Bench.Clear(1);
        for (int i = 0; i < 3; i++)
        {
            await Bench.Give<KoishiImpulse>(PileType.Hand, upgraded: i == 1);
        }
        await Bench.Give<StrikeKoishi>(PileType.Hand);
        await Bench.Give<KoishiWandering>(PileType.Hand);
        await Shown("1 energy", 2, [true, true, false]);
        await Shot("combat");
        await PlayerCmd.SetEnergy(0, Bench.Me);
        await Shown("0 energy", 1, [true, false, false]);
        await PlayerCmd.SetEnergy(3, Bench.Me);
        await Shown("3 energy", 4, [true, true, true]);
    }

    /// <summary>Le coût affiché est celui que la carte aura à son tour : ici, 2 de moins par carte Inconsciente déjà jouée.</summary>
    private static async Task ComputedCost()
    {
        await Bench.Clear(1);
        CardModel strike = await Bench.Give<StrikeKoishi>(PileType.Hand);
        await Bench.Give<KoishiImpulse>(PileType.Hand);
        MechanicsTests.Discounted = await Bench.Give<KoishiImpulse>(PileType.Hand);
        strike.AddKeyword(Instinct.Unconscious);
        // Une carte jouée rafraîchit la main après son effet ; ici, rien ne l'a été.
        PileType.Hand.GetPile(Bench.Me).InvokeContentsChanged();
        Report.Equal("ordinary card free, then 1, then 5 less 2 per card", "0, 1, 1", await Costs());
        await HandOrder.MoveToFarLeft(MechanicsTests.Discounted);
        Report.Equal("the discounted one first", "5, 0, 1", await Costs());
        Instinct.Gain(Bench.Me, 1);
        await Task.Delay(300);
        Label label = UiHelper.FindAll<Label>(NCombatRoom.Instance!.Ui).Single(l => l.Name == "KoishiInstinct");
        Report.Check("expected Instinct follows a gain", label.Text.Contains('3'), label.Text);
        await Shot("cost");
        MechanicsTests.Discounted = null;
    }

    private static async Task<string> Costs()
    {
        await Bench.Settle();
        await Task.Delay(300);
        return string.Join(", ", NPlayerHand.Instance!.ActiveHolders.Select(holder => holder.CardNode!.GetNode<Label>("%EnergyLabel").Text));
    }

    /// <summary>Par le vrai écran de choix : la carte choisie revient dans la main à sa nouvelle place.</summary>
    private static async Task Choice()
    {
        await Bench.Clear(3);
        await Bench.Give<DefendKoishi>(PileType.Draw);
        CardModel a = await Bench.Give<StrikeKoishi>(PileType.Hand), b = await Bench.Give<DefendKoishi>(PileType.Hand), c = await Bench.Give<KoishiImpulse>(PileType.Hand);
        CardModel whim = await Bench.Give<KoishiOnAWhim>(PileType.Hand, upgraded: true), low = await Bench.Give<KoishiHatPulledLow>(PileType.Hand);
        await Bench.Settle();
        Bench.SelectorScope!.Dispose();
        try
        {
            CardModel drawn = PileType.Draw.GetPile(Bench.Me).Cards[0];
            Report.Check("On a Whim+ played", whim.TryManualPlay(null));
            await Pick(c, "choice");
            await Pick(b);
            await Bench.Settle();
            await Task.Delay(500);
            SameOrder("two cards to the far left", b, c, a, low, drawn);
            Report.Check("Hat Pulled Low played", low.TryManualPlay(null));
            await Pick(c);
            await Bench.Settle();
            await Task.Delay(500);
            SameOrder("one card to the far right", b, a, drawn, c);
            await Shot("moved");
        }
        finally
        {
            Bench.SelectorScope = CardSelectorStack.SetTestSelector(Bench.Selector);
        }
    }

    /// <summary>Les vingt textes les plus longs, en français, dix par capture ; un sur deux est amélioré.</summary>
    private static async Task LongestTexts()
    {
        LocManager.Instance.SetLanguage("fra");
        CanvasLayer layer = new() { Layer = 100 };
        NGame.Instance!.AddChild(layer);
        layer.AddChild(new ColorRect { Color = Colors.Black, Size = new Vector2(1920, 1080) });
        try
        {
            List<CardModel> longest = ModelDb.CardPool<KoishiCardPool>().AllCards.OrderByDescending(card => card.Description.GetRawText().Length).Take(20).ToList();
            for (int page = 0; page < 2; page++)
            {
                List<NCard> shown = [];
                foreach ((int i, CardModel canonical) in longest.Skip(10 * page).Take(10).Index())
                {
                    CardModel card = Bench.Me.Creature.CombatState!.CreateCard(canonical, Bench.Me);
                    if (i % 2 == 1)
                    {
                        CardCmd.Upgrade(card);
                    }
                    NCard node = NCard.Create(card)!;
                    layer.AddChild(node);
                    node.Position = new Vector2(200 + 380 * (i % 5), 270 + 530 * (i / 5));
                    node.Scale = Vector2.One * 1.15f;
                    node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
                    shown.Add(node);
                }
                await Task.Delay(500);
                await Shot($"texts{page + 1}");
                shown.ForEach(node => node.QueueFree());
            }
        }
        finally
        {
            layer.QueueFree();
            LocManager.Instance.SetLanguage("eng");
        }
    }

    private static async Task Pick(CardModel card, string? shot = null)
    {
        NPlayerHand hand = NPlayerHand.Instance!;
        await Bench.WaitUntil(() => hand.IsInCardSelection && ShownHand().Contains(card), 10, "choice of " + card.Id.Entry);
        await Task.Delay(300);
        if (shot != null)
        {
            await Shot(shot);
        }
        NCardHolder holder = hand.GetCardHolder(card)!;
        holder.EmitSignal(NCardHolder.SignalName.Pressed, holder);
        await Task.Delay(300);
        HarmonyLib.AccessTools.Method(typeof(NPlayerHand), "OnSelectModeConfirmButtonPressed").Invoke(hand, [null]);
    }

    private static void SameOrder(string what, params CardModel[] expected)
    {
        IReadOnlyList<CardModel> pile = PileType.Hand.GetPile(Bench.Me).Cards;
        Report.Check($"{what}: hand", pile.SequenceEqual(expected), string.Join(", ", pile.Select(card => card.Id.Entry)));
        Report.Check($"{what}: screen", ShownHand().SequenceEqual(expected), string.Join(", ", ShownHand().Select(card => card.Id.Entry)));
    }

    /// <summary>L'Instinct prévu près de l'énergie, le coût de chaque carte Inconsciente et celles qui partiraient, en or.</summary>
    private static async Task Shown(string when, int instinct, bool[] planned)
    {
        await Bench.Settle();
        await Task.Delay(800);
        Label? label = UiHelper.FindAll<Label>(NCombatRoom.Instance!.Ui).SingleOrDefault(l => l.Name == "KoishiInstinct");
        Report.Check($"{when}: expected Instinct shown", label?.Text.Contains(instinct.ToString()) == true, label?.Text ?? "no label");
        List<NCard> cards = UiHelper.FindAll<NCard>(NCombatRoom.Instance.Ui.Hand).Where(c => c.Model is UnconsciousCard).OrderBy(c => c.GlobalPosition.X).ToList();
        Report.Equal($"{when}: Instinct costs", "1, 1, 1", string.Join(", ", cards.Select(c => c.GetNode<Label>("%EnergyLabel").Text)));
        Report.Equal($"{when}: planned cards glow", string.Join(", ", planned), string.Join(", ", cards.Select(Glows)));
    }

    /// <summary>Une surbrillance cachée garde sa couleur : seule la largeur de son shader retombe à zéro.</summary>
    private static bool Glows(NCard card) => card.CardHighlight.Modulate == NCardHighlight.gold
        && ((ShaderMaterial)card.CardHighlight.Material).GetShaderParameter("width").AsSingle() > 0.01f;

    private static async Task Room(RoomType type, MapPointType point, string name)
    {
        await RunManager.Instance.EnterRoomDebug(type, point, showTransition: false).WaitAsync(TimeSpan.FromSeconds(20));
        await Task.Delay(1200);
        await Shot(name);
    }

    /// <summary>Capture à côté du fichier de résultats, seulement avec un vrai rendu (SHOTS=1).</summary>
    private static async Task Shot(string name)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }
        await NGame.Instance!.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string folder = Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("KOISHI_TEST_OUT"))!;
        NGame.Instance.GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder, name + ".png"));
    }

    public static async Task Ending()
    {
        await Bench.StartRun();
        await Step("the Architect's room leads to the victory screen", async () =>
        {
            await RunManager.Instance.EnterRoomDebug(RoomType.Event, MapPointType.Unknown, ModelDb.Event<MegaCrit.Sts2.Core.Models.Events.TheArchitect>(), showTransition: false).WaitAsync(TimeSpan.FromSeconds(20));
            for (int i = 0; i < 30 && NOverlayStack.Instance?.Peek() is not NGameOverScreen; i++)
            {
                await Task.Delay(700);
                NEventOptionButton? option = UiHelper.FindAll<NEventOptionButton>(NRun.Instance!).FirstOrDefault(b => !b.Option.IsLocked);
                if (option != null)
                {
                    Report.Info($"option \"{option.Option.Title.GetFormattedText()}\"");
                    await UiHelper.Click(option);
                }
            }
            Report.Check("victory screen shown", NOverlayStack.Instance?.Peek() is NGameOverScreen);
            await Task.Delay(2500);
            await Shot("victory");
        });
    }

    private static async Task Step(string name, Func<Task> body)
    {
        Report.TakeErrors();
        try
        {
            await body().WaitAsync(TimeSpan.FromSeconds(40));
        }
        catch (Exception e)
        {
            Report.Check(name, false, "exception " + e);
        }
        List<string> errors = Report.TakeErrors();
        Report.Check($"{name}: no error logged", errors.Count == 0, string.Join(" || ", errors));
    }
}
