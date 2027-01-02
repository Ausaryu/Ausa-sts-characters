using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using KoishiKomeiji.Potions;

namespace KoishiTest;

/// <summary>Les reliques et les potions de Koishi, et ce que le jeu lui propose.</summary>
public static partial class EffectTests
{
    /// <summary>À la suite d'ItemTests, dans la même partie.</summary>
    public static async Task RunItems()
    {
        await Found();
        await Relics();
        await Potions();
    }

    private static async Task Relics()
    {
        // Le deck n'a plus d'Inconsciente : il en faut pour les reliques du premier tour.
        for (int i = 0; i < 8; i++)
        {
            await CardPileCmd.Add(Bench.Run.CreateCard(ModelDb.Card<KoishiImpulse>(), Bench.Me), PileType.Deck);
        }

        await Test("Touch of Orobas, Dreaming Third Eye", async () =>
        {
            TouchOfOrobas touch = (TouchOfOrobas)ModelDb.Relic<TouchOfOrobas>().ToMutable();
            Report.Check("offered to Koishi", touch.SetupForPlayer(Bench.Me));
            await RelicCmd.Obtain(touch, Bench.Me);
            Report.Check("the starter relic is replaced", Bench.Me.Relics.OfType<KoishiDreamingThirdEye>().Count() == 1 && !Bench.Me.Relics.OfType<KoishiClosedThirdEye>().Any(),
                string.Join(", ", Bench.Me.Relics.Select(relic => relic.Id.Entry)));
            await Bench.Fight();
            Report.Check("2 Unconscious cards, then the draw", Bench.Pile(PileType.Hand) == 7 && PileType.Hand.GetPile(Bench.Me).Cards.Take(2).All(Instinct.IsUnconscious), $"{Bench.Pile(PileType.Hand)}");
            Report.Equal("2 Instinct more", 1 + 3 + 2, Instinct.Expected(Bench.Me));
            await Bench.EndTurn();
            Report.Equal("turn 2", (5, 1 + 3), (Bench.Pile(PileType.Hand), Instinct.Expected(Bench.Me)));
        });
        foreach (RelicModel relic in Bench.Me.Relics.ToList())
        {
            await RelicCmd.Remove(relic);
        }

        await WithRelic<KoishiFamilyPortrait>("Family Portrait", async relic =>
        {
            List<CardModel> offered = [];
            Bench.Selector.Next = (options, _, _) => (offered = options).TakeLast(1);
            await Bench.Fight();
            Report.Check("only Unconscious cards", offered.Count > 0 && offered.All(Instinct.IsUnconscious));
            Report.Check("the chosen one, after the draw", Bench.Pile(PileType.Hand) == 6 && PileType.Hand.GetPile(Bench.Me).Cards[^1] == offered[^1]);
            await Bench.EndTurn();
            Report.Equal("turn 2", 5, Bench.Pile(PileType.Hand));
            Bench.Selector.Next = null;
        });
        await WithRelic<KoishiEmptyTeacup>("Empty Teacup", async relic =>
        {
            for (int fight = 1; fight <= 2; fight++)
            {
                await Bench.Fight();
                await Ready(5);
                await Played(await Bench.Give<KoishiWandering>(PileType.Hand));
                await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
                await Bench.EndTurn();
                Report.Equal($"fight {fight}: energy spent", 0, s_end.Block);
                await Played(await Bench.Give<KoishiWandering>(PileType.Hand));
                await Bench.EndTurn();
                Report.Equal($"fight {fight}: none spent", 12, s_end.Block);
                await Bench.EndTurn();
                Report.Equal($"fight {fight}: once per combat", 0, s_end.Block);
                if (fight == 1)
                {
                    // Un combat gagné : c'est là que la relique se recharge.
                    await CreatureCmd.Kill(Bench.Enemies.ToList());
                    await CombatManager.Instance.CheckWinCondition();
                    await Bench.WaitUntil(() => !CombatManager.Instance.IsInProgress, 20, "combat won");
                }
            }
        });
        await WithRelic<KoishiRibbonedHat>("Ribboned Hat", async relic =>
        {
            foreach ((int count, int block) in new[] { (2, 0), (3, 4), (5, 4) })
            {
                await Ready(5);
                for (int i = 0; i < count; i++)
                {
                    (await Bench.Give<KoishiPebbles>(PileType.Hand)).BaseReplayCount = i == 0 ? 1 : 0;
                }
                await Bench.EndTurn();
                Report.Equal($"{count} cards, one replayed", (0, block), (s_end.Block, s_after.Block));
            }
        });
        await WithRelic<KoishiBorrowedPhone>("Borrowed Phone", async relic =>
        {
            await Ready(5);
            relic.CardsPlayed = 7;
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("9 cards", (9, 5), (relic.CardsPlayed, Bench.Pile(PileType.Hand)));
            Report.Equal("kept by the save", 9, ((KoishiBorrowedPhone)RelicModel.FromSerializable(relic.ToSerializable())).CardsPlayed);
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("at the tenth, 2 more cards", (1, 7), (relic.CardsPlayed, Bench.Pile(PileType.Hand)));
            await Bench.EndTurn();
            Report.Equal("for one turn", 5, Bench.Pile(PileType.Hand));
        });
        await WithRelic<KoishiBlueRose>("Blue Rose", async relic =>
        {
            await Ready(0);
            Report.Equal("expected Instinct", 2, Instinct.Expected(Bench.Me));
            CardModel a = await Bench.Give<KoishiImpulse>(PileType.Hand), b = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.EndTurn();
            Plays("one more", a, b);
        });
        await WithRelic<KoishiPebbleJar>("Jar of Pebbles", async relic =>
        {
            await Ready(5);
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            Report.Equal("an ordinary Attack", 6, Bench.Lost(s_target));
            await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("an Attack which costs 1", 6 + 7, Bench.Lost(s_target));
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.Give<KoishiSkippingStone>(PileType.Hand);
            CardModel strike = await Bench.Give<StrikeKoishi>(PileType.Hand);
            CardCmd.ApplyKeyword(strike, Instinct.Unconscious);
            await Bench.EndTurn();
            Report.Equal("each Attack which costs 0", (13 + (3 + 2) + (3 + 2) + (6 + 2), 3 + 2), (Bench.Lost(s_target), Bench.Lost(s_other)));
        });
        await WithRelic<KoishiRibbonKnot>("Ribbon Knot", async relic =>
        {
            await Ready(5);
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            await Bench.Give<KoishiSmoothPebble>(PileType.Hand);
            await Bench.Give<KoishiDanmakuParanoia>(PileType.Hand);
            await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            await Bench.EndTurn();
            // Paranoïa des danmaku frappe 5 fois entre deux Inconscientes.
            Report.Equal("first hit of the first Unconscious Attack", 6 + (5 * 3 + 6) + 11, Bench.Lost(s_target));
            await Bench.Give<KoishiAbsentSwing>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("each turn, and every enemy it hits", (38 + 13, 13), (Bench.Lost(s_target), Bench.Lost(s_other)));
        });
    }

    private static async Task Potions()
    {
        await Test("Rose Water", async () =>
        {
            await Bench.Fight();
            await Ready(0);
            int before = Instinct.Expected(Bench.Me);
            await Drink<KoishiRoseWater>();
            Report.Equal("Instinct gained", 3, Instinct.Expected(Bench.Me) - before);
            await Bench.EndTurn();
            await PlayerCmd.SetEnergy(0, Bench.Me);
            Report.Equal("for this turn", 1, Instinct.Expected(Bench.Me));
        });
        await Test("Drops of Oblivion", async () =>
        {
            for (int i = 0; i < 10; i++)
            {
                await Ready(0);
                List<CardModel> offered = [];
                Bench.Selector.Next = (options, _, _) => [(offered = options)[1]];
                await Drink<KoishiOblivionDrops>();
                Report.Check("three Unconscious cards", offered.Count == 3 && offered.All(card => card is UnconsciousCard) && offered.DistinctBy(card => card.Id).Count() == 3,
                    string.Join(", ", offered.Select(card => card.Id.Entry)));
                Hand("the chosen one", offered[1]);
                Report.Equal("free", "0 True", string.Join(", ", Instinct.Forecast(Bench.Me).Select(f => $"{f.Cost} {f.Plays}")));
            }

            await Ready(0);
            Bench.Selector.Next = (_, _, _) => [];
            await Drink<KoishiOblivionDrops>();
            Hand("nothing chosen");
            Report.Equal("but offered", 1, Bench.Selector.Calls);

            await Ready(0);
            KoishiHatedPhilosophy card = await Bench.Give<KoishiHatedPhilosophy>(PileType.Hand);
            card.AddKeyword(CardKeyword.Retain);
            card.MakeFreeThisTurn();
            await Bench.EndTurn();
            Plays("free this turn", card);
            Report.Check("not the next one", !card.IsFreeThisTurn);
        });
        await Test("Elixir of the Id", async () =>
        {
            await Ready(0);
            await Drink<KoishiIdElixir>();
            CardModel a = await Bench.Give<KoishiPebbles>(PileType.Hand), b = await Bench.Give<KoishiPebbles>(PileType.Hand), c = await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Plays("the next two, once more each", a, a, b, b, c);
            await Drink<KoishiIdElixir>();
            a = await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Plays("one only", a, a);
            Report.Equal("lost after the turn", 0, Bench.Amount<KoishiIdElixirPower>(Bench.Hero));
        });
    }

    /// <summary>Récompenses, boutique, et effets qui ne proposent que des rares ou des anciennes.</summary>
    private static async Task Found()
    {
        await Test("no Ice Cream", () =>
        {
            RelicModel iceCream = ModelDb.Relic<IceCream>();
            Report.Check("not in the bag of the player", !Bench.Me.RelicGrabBag.Contains(iceCream));
            Report.Check("not allowed in the chests", !iceCream.IsAllowed(Bench.Run));
            Report.Check("another rare relic still is", ModelDb.Relic<KoishiBlueRose>().IsAllowed(Bench.Run));
            List<RelicModel> chest = [];
            while (chest.Count < 300 && Bench.Run.SharedRelicGrabBag.PullFromFront(RelicRarity.Rare, Bench.Run) is { } relic)
            {
                chest.Add(relic);
            }
            Report.Check($"none of the {chest.Count} rare relics of the chests", chest.Count > 0 && !chest.Any(relic => relic is IceCream));
            return Task.CompletedTask;
        });
        await Test("card rewards", () =>
        {
            foreach (RoomType room in new[] { RoomType.Monster, RoomType.Elite, RoomType.Boss })
            {
                List<CardModel> cards = [];
                for (int i = 0; i < 100; i++)
                {
                    List<CardModel> reward = CardFactory.CreateForReward(Bench.Me, 3, CardCreationOptions.ForRoom(Bench.Me, room)).Select(result => result.Card).ToList();
                    Report.Check("three different cards", reward.DistinctBy(card => card.Id).Count() == 3);
                    cards.AddRange(reward);
                }
                Report.Check($"{room}: cards of Koishi, none for several players",
                    cards.All(card => card.Pool is KoishiCardPool && card.MultiplayerConstraint != CardMultiplayerConstraint.MultiplayerOnly && card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare),
                    string.Join(", ", cards.CountBy(card => card.Rarity)));
                Report.Check($"{room}: rares", room == RoomType.Boss ? cards.All(card => card.Rarity == CardRarity.Rare) : cards.Any(card => card.Rarity == CardRarity.Rare));
            }
            return Task.CompletedTask;
        });
        await Test("shop", () =>
        {
            HashSet<Type> potions = [];
            for (int i = 0; i < 50; i++)
            {
                MerchantInventory shop = MerchantInventory.CreateForNormalMerchant(Bench.Me);
                List<CardModel?> cards = shop.CharacterCardEntries.Select(entry => entry.CreationResult?.Card).ToList();
                Report.Check("five cards of Koishi", cards.Count == 5 && cards.All(card => card?.Pool is KoishiCardPool) && cards.DistinctBy(card => card!.Id).Count() == 5, string.Join(", ", cards.Select(card => card?.Id.Entry)));
                Report.Check("relics, without Ice Cream", shop.RelicEntries.All(entry => entry.Model is not null and not IceCream));
                potions.UnionWith(shop.PotionEntries.Select(entry => entry.Model!.GetType()));
            }
            Report.Check("the potions of Koishi come up", potions.Contains(typeof(KoishiRoseWater)) || potions.Contains(typeof(KoishiOblivionDrops)) || potions.Contains(typeof(KoishiIdElixir)));
            return Task.CompletedTask;
        });
        await Test("effects which offer rare cards", async () =>
        {
            Report.Check("Arcane Scroll", await AddedBy<ArcaneScroll>() is [{ Rarity: CardRarity.Rare, Pool: KoishiCardPool }]);
            List<CardModel> offered = [];
            Bench.Selector.Next = (options, _, _) => (offered = options).Take(1);
            List<CardModel> added = await AddedBy<HeftyTablet>();
            Report.Check("Hefty Tablet", offered.Count == 3 && offered.All(card => card is { Rarity: CardRarity.Rare, Pool: KoishiCardPool }) && added.Contains(offered[0]), string.Join(", ", offered.Select(card => card.Id.Entry)));
            Bench.Selector.Next = null;
        });
        await Test("Dusty Tome", async () =>
        {
            for (int i = 0; i < 5; i++)
            {
                DustyTome tome = (DustyTome)ModelDb.Relic<DustyTome>().ToMutable();
                tome.SetupForPlayer(Bench.Me);
                Report.Check("an Ancient card of Koishi", tome.AncientCard is { } id && ModelDb.GetById<CardModel>(id) is KoishiRoseOfTheDeep or KoishiUnconsciousForm, tome.AncientCard?.Entry ?? "");
            }
            await Task.CompletedTask;
        });
    }

    /// <summary>Les cartes que la relique ajoute au deck ; rien n'en reste ensuite.</summary>
    private static async Task<List<CardModel>> AddedBy<T>() where T : RelicModel
    {
        List<CardModel> before = Bench.Me.Deck.Cards.ToList();
        RelicModel relic = await RelicCmd.Obtain<T>(Bench.Me);
        List<CardModel> added = Bench.Me.Deck.Cards.Except(before).ToList();
        foreach (CardModel card in added)
        {
            await CardPileCmd.RemoveFromDeck(card);
        }
        await RelicCmd.Remove(relic);
        return added;
    }

    private static Task WithRelic<T>(string name, Func<T, Task> body) where T : RelicModel => Test(name, async () =>
    {
        T relic = await RelicCmd.Obtain<T>(Bench.Me);
        try
        {
            await body(relic);
        }
        finally
        {
            await RelicCmd.Remove(relic);
        }
    });

    /// <summary>Boit la potion par la file du jeu, comme un joueur.</summary>
    private static async Task Drink<T>() where T : PotionModel
    {
        await PotionCmd.TryToProcure<T>(Bench.Me);
        PotionModel potion = Bench.Me.Potions.Single(held => held is T);
        potion.EnqueueManualUse(Bench.Hero);
        await Bench.Settle();
        Report.Check("drunk", !Bench.Me.Potions.Any());
    }
}
