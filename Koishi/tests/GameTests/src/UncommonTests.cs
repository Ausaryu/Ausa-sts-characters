using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;

namespace KoishiTest;

/// <summary>Les cartes peu communes et leurs pouvoirs.</summary>
public static partial class EffectTests
{
    /// <summary>L'état du combat après la séquence, avant ce qui vient en fin de tour.</summary>
    private static Effect s_end = new();

    public static async Task RunUncommon()
    {
        await Bench.StartRun();
        await Bench.Fight();
        Report.TakeErrors();
        await UncommonUnconscious();
        await Neighbors();
        await UncommonConscious();
        await Powers();
    }

    private static async Task UncommonUnconscious()
    {
        Func<Task> impulse = () => Bench.Give<KoishiImpulse>(PileType.Hand);
        Func<Task> strike = () => Bench.Give<StrikeKoishi>(PileType.Hand);
        Func<Task> defend = () => Bench.Give<DefendKoishi>(PileType.Hand);

        await EndTurn<KoishiSubterraneanRose>("alone", new(10), new(13));
        await EndTurn<KoishiSubterraneanRose>("after a played card", new(20), new(26), left: impulse);
        await EndTurn<KoishiReleaseOfTheId>("", new(8), new(8));
        await EndTurn<KoishiReleaseOfTheId>("replayed", new(19), new(21), replay: true);
        await EndTurn<KoishiRorschach>("alone", new(6), new(8));
        await EndTurn<KoishiRorschach>("after an Attack left in hand", new(12), new(16), left: strike);
        await EndTurn<KoishiRorschach>("after a Skill left in hand", new(6, 6), new(8, 8), left: defend);
        await EndTurn<KoishiRorschach>("after a Power", new(6), new(8), left: () => Bench.Give<KoishiEmptyMind>(PileType.Hand));
        await EndTurn<KoishiRorschach>("replayed after an Attack", new(24), new(32), left: strike, replay: true);
        await EndTurn<KoishiClimbingBramble>("alone", new(4), new(5));
        await EndTurn<KoishiClimbingBramble>("third", new(12), new(15), left: async () => { await impulse(); await impulse(); });
        await EndTurn<KoishiClimbingBramble>("replayed, second", new(16), new(20), left: impulse, replay: true);
        await EndTurn<KoishiClimbingBramble>("after a replayed card", new(8), new(10), left: async () => (await Bench.Give<KoishiImpulse>(PileType.Hand)).BaseReplayCount = 2);
        await EndTurn<KoishiBramblyRoseGarden>("first", new(11, Other: 11, Vulnerable: 1, OtherVulnerable: 1), new(14, Other: 14, Vulnerable: 2, OtherVulnerable: 2));
        await EndTurn<KoishiBramblyRoseGarden>("second", new(11, Other: 11), new(14, Other: 14), left: impulse);
        await EndTurn<KoishiBramblyRoseGarden>("first, replayed", new(27, Other: 27, Vulnerable: 2, OtherVulnerable: 2), new(35, Other: 35, Vulnerable: 4, OtherVulnerable: 4), replay: true);
        await EndTurn<KoishiCursedRing>("", new(6, Vulnerable: 1), new(8, Vulnerable: 2));
        await EndTurn<KoishiCursedRing>("replayed", new(15, Vulnerable: 2), new(20, Vulnerable: 4), replay: true);
        await EndTurn<KoishiDanmakuParanoia>("alone", new(9), new(12));
        await EndTurn<KoishiDanmakuParanoia>("between two Unconscious cards", new(15), new(20), left: impulse, right: impulse);
        await EndTurn<KoishiDanmakuParanoia>("nothing to its right", new(9), new(12), left: impulse);
        await EndTurn<KoishiDanmakuParanoia>("an ordinary card to its right", new(9), new(12), left: impulse, right: strike);
        await EndTurn<KoishiSelflessLove>("1 energy left", new(11), new(14), energy: 1);
        await EndTurn<KoishiSelflessLove>("2 energy left", new(11, 9), new(14, 12), energy: 2);

        await EndTurn<KoishiHomingPebble>("", new(3), new(5), hand: 6, after: Returned);
        await EndTurn<KoishiHomingPebble>("replayed", new(6), new(10), hand: 6, replay: true, after: Returned);

        await EndTurn<KoishiSuperEgo>("alone", new(Block: 13), new(Block: 17));
        await EndTurn<KoishiMindEcho>("alone", new(), new(Block: 5));
        await EndTurn<KoishiClosedEye>("", new(Block: 5, Weak: 1, OtherWeak: 1), new(Block: 8, Weak: 1, OtherWeak: 1));
        await EndTurn<KoishiLetItFlow>("", new(Block: 5), new(Block: 8), after: _ => Report.Equal("energy", 4, Bench.Me.PlayerCombatState!.Energy));
        await EndTurn<KoishiLetItFlow>("replayed", new(Block: 10), new(Block: 16), replay: true, after: _ => Report.Equal("energy", 5, Bench.Me.PlayerCombatState!.Energy));
        await EndTurn<KoishiBedOfRoses>("alone", new(Block: 4), new(Block: 5), left: impulse);
        await EndTurn<KoishiBedOfRoses>("two to its right", new(Block: 8), new(Block: 11), right: async () => { await impulse(); await strike(); await impulse(); });
        await EndTurn<KoishiBedOfRoses>("one too expensive to its right", new(Block: 6), new(Block: 8), right: () => Bench.Give<KoishiSubterraneanRose>(PileType.Hand), energy: 0);
        await EndTurn<KoishiImCallingYou>("first", new(Weak: 1, Vulnerable: 1), new(Weak: 2, Vulnerable: 2), energy: 0);
        await EndTurn<KoishiImCallingYou>("second", new(Weak: 1), new(Weak: 2), left: impulse);
        await EndTurn<KoishiImCallingYou>("first, replayed", new(Weak: 2, Vulnerable: 2), new(Weak: 4, Vulnerable: 4), replay: true);

        await Both("Youkai Polygraph", async up =>
        {
            await Ready(5);
            for (int i = 0; i < 6 && !s_target.Monster!.IntendsToAttack; i++)
            {
                await Bench.EndTurn();
            }
            await Ready(5);
            await Bench.Give<KoishiYoukaiPolygraph>(PileType.Hand, up);
            Report.Check("the enemy intends to attack", s_target.Monster!.IntendsToAttack);
            await Bench.EndTurn();
            Report.Equal("Block too", up ? new Effect(9, 8) : new(7, 6), s_end);

            await Ready(5);
            await Bench.Give<KoishiYoukaiPolygraph>(PileType.Hand, up);
            await CreatureCmd.Stun(s_target);
            await Bench.EndTurn();
            Report.Equal("stunned: damage only", up ? new Effect(9) : new(7), s_end);
        });
        await Both("Release of the Id on later turns", async up =>
        {
            await Ready(5);
            CardModel card = await Bench.Give<KoishiReleaseOfTheId>(PileType.Hand, up);
            card.AddKeyword(CardKeyword.Retain);
            await Bench.EndTurn();
            await CardPileCmd.Add(card, PileType.Hand);
            await Bench.EndTurn();
            int step = up ? 5 : 3;
            Report.Equal("8, then more", 16 + step, Bench.Lost(s_target));
            CardCmd.Downgrade(card);
            Report.Equal("kept when downgraded", 8 + 2 * step, card.DynamicVars.Damage.IntValue);
        });
        await Both("Faithful Pebble on later turns", async up =>
        {
            await Ready(5);
            CardModel a = await Bench.Give<KoishiHomingPebble>(PileType.Hand, up), b = await Bench.Give<KoishiHomingPebble>(PileType.Hand, up);
            CardModel gone = await Bench.Give<KoishiHomingPebble>(PileType.Hand, up);
            gone.AddKeyword(CardKeyword.Exhaust);
            for (int turn = 1; turn <= 2; turn++)
            {
                await Bench.EndTurn();
                IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
                Report.Check($"turn {turn}: both are back", hand.Count == 7 && hand.Contains(a) && hand.Contains(b), $"{hand.Count}");
                Report.Equal($"turn {turn}: no power left", 0, Bench.Hero.Powers.Count);
            }
            Report.Equal("not the exhausted one", PileType.Exhaust, gone.Pile?.Type);
            Report.Equal("damage", 5 * (up ? 5 : 3), Bench.Lost(s_target));
            // Repioché avant son retour : il y est déjà.
            await Bench.Clear(3);
            a = await Bench.Give<KoishiHomingPebble>(PileType.Hand, up);
            await Bench.EndTurn();
            Report.Check("drawn again from the discard pile", PileType.Hand.GetPile(Bench.Me).Cards.SequenceEqual([a]));
        });
    }

    private static void Returned(CardModel card)
    {
        Report.Equal("back in hand", PileType.Hand, card.Pile?.Type);
        Report.Equal("no power left", 0, Bench.Hero.Powers.Count);
    }

    /// <summary>Surmoi et Écho mental, qui changent le sort de leur voisine de droite.</summary>
    private static async Task Neighbors()
    {
        await Both("Super-Ego holds back the next card", async up =>
        {
            await Ready(5);
            CardModel ego = await Bench.Give<KoishiSuperEgo>(PileType.Hand, up);
            CardModel held = await Bench.Give<KoishiImpulse>(PileType.Hand), last = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiOutOfSight>(PileType.Hand);
            await PowerCmd.Apply<KoishiOutOfSightPower>(Bench.Ctx, Bench.Hero, 100, Bench.Hero, null);
            Report.Equal("forecast", "True, False, True", string.Join(", ", Instinct.Forecast(Bench.Me).Select(f => f.Plays)));
            await Bench.EndTurn();
            Plays("the one after it plays", ego, last);
            Report.Equal("not too expensive: no Out of Sight", up ? 17 : 13, s_end.Block);
        });
        await Both("Super-Ego next to an ordinary card", async up =>
        {
            await Ready(5);
            CardModel ego = await Bench.Give<KoishiSuperEgo>(PileType.Hand, up);
            await Bench.Give<StrikeKoishi>(PileType.Hand);
            CardModel last = await Bench.Give<KoishiImpulse>(PileType.Hand);
            Report.Equal("forecast", "True, True", string.Join(", ", Instinct.Forecast(Bench.Me).Select(f => f.Plays)));
            await Bench.EndTurn();
            Plays("nobody held back", ego, last);
        });
        await Both("Super-Ego too expensive", async up =>
        {
            await Ready(0);
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiSuperEgo>(PileType.Hand, up);
            CardModel free = await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Plays("nobody held back", first, free);
        });
        await Both("Mind Echo", async up =>
        {
            await Ready(1);
            CardModel echo = await Bench.Give<KoishiMindEcho>(PileType.Hand, up);
            CardModel echoed = await Bench.Give<KoishiImpulse>(PileType.Hand), free = await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Plays("the next card twice, paid once", echo, echoed, echoed, free);
            await CardPileCmd.Add(echoed, PileType.Hand);
            await Bench.EndTurn();
            Plays("once without the echo", echoed);
        });
        await Both("Mind Echo twice in a row", async up =>
        {
            await Ready(5);
            CardModel a = await Bench.Give<KoishiMindEcho>(PileType.Hand, up), b = await Bench.Give<KoishiMindEcho>(PileType.Hand, up);
            CardModel last = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.EndTurn();
            Plays("one more time only", a, b, b, last, last);
            Report.Equal("Block: 3 Echoes, 2 first cards at most", up ? 15 : 0, s_end.Block);
        });
        await Both("Mind Echo lost", async up =>
        {
            await Ready(0);
            CardModel echo = await Bench.Give<KoishiMindEcho>(PileType.Hand, up), costly = await Bench.Give<KoishiSubterraneanRose>(PileType.Hand);
            CardModel free = await Bench.Give<KoishiPebbles>(PileType.Hand);
            costly.AddKeyword(CardKeyword.Retain);
            await Bench.EndTurn();
            Plays("too expensive: neither it nor the next one", echo, free);
            await Bench.EndTurn();
            Plays("nothing kept on the next turn", costly);
            await Ready(5);
            echo = await Bench.Give<KoishiMindEcho>(PileType.Hand, up);
            await Bench.Give<StrikeKoishi>(PileType.Hand);
            free = await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Plays("an ordinary card to its right", echo, free);
        });
    }

    private static async Task UncommonConscious()
    {
        await Play<KoishiSpontaneousStrike>("Spontaneous Blow, leftmost", 0, new(10), new(14), async (card, up) =>
        {
            await Bench.Give<DefendKoishi>(PileType.Hand);
            await Played(card);
        });
        await Play<KoishiSpontaneousStrike>("Spontaneous Blow, elsewhere", 1, new(10), new(14), async (card, up) =>
        {
            CardModel other = await Bench.Give<DefendKoishi>(PileType.Hand);
            Report.Equal("free", 0, card.EnergyCost.GetAmountToSpend());
            await HandOrder.MoveToFarRight(card);
            Report.Equal("no longer", (1, 1), (card.EnergyCost.GetAmountToSpend(), other.EnergyCost.GetAmountToSpend()));
            await Played(card);
        });
        await Play<KoishiRoseCapriccio>("Rose Capriccio", 2, new(14), new(19), async (card, up) =>
        {
            int before = Instinct.Expected(Bench.Me);
            await Played(card);
            Report.Equal("expected Instinct: 2 energy less, 1 gained", before - 1, Instinct.Expected(Bench.Me));
        });
        await Play<KoishiStarAndHeart>("Sprinkle Star and Heart", 1, new(6, Other: 6), new(9, Other: 9), async (card, up) =>
        {
            CardModel drawn = PileType.Draw.GetPile(Bench.Me).Cards[0];
            await Played(card);
            Hand("one drawn", drawn);
        });
        await Play<KoishiHyperPerception>("Hyper-Reactive Sense", 0, new(), new(), async (card, up) =>
        {
            CardModel a = await Bench.Give<StrikeKoishi>(PileType.Hand), b = await Bench.Give<DefendKoishi>(PileType.Hand);
            int before = Instinct.Expected(Bench.Me);
            Choose(a);
            await Played(card);
            Hand("one discarded", b);
            Report.Equal("Instinct gained", up ? 3 : 2, Instinct.Expected(Bench.Me) - before);
        });
        await Play<KoishiTidyThoughts>("Tidy Thoughts", 0, new(), new(), async (card, up) =>
        {
            (CardModel a, CardModel b, CardModel c) = await Three();
            List<CardModel> drawn = PileType.Draw.GetPile(Bench.Me).Cards.Take(up ? 3 : 2).ToList();
            List<CardModel> offered = [];
            Queue<CardModel> choices = new([b, a]);
            Bench.Selector.Next = (options, _, _) =>
            {
                offered = options;
                return [choices.Dequeue()];
            };
            await Played(card);
            Hand("one to each side", [b, c, .. drawn, a]);
            Report.Check("another card", !offered.Contains(b));
            Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type);
        });
        await Play<KoishiTidyThoughts>("Tidy Thoughts with nothing to draw", 0, new(), new(), async (card, up) =>
        {
            CardModel only = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await CardPileCmd.RemoveFromCombat(PileType.Draw.GetPile(Bench.Me).Cards.ToList());
            await Played(card);
            Hand("the only card stays", only);
        });
        await Play<KoishiDigDeep>("Dig Deep", 1, new(), new(), async (card, up) =>
        {
            CardModel kept = await Bench.Give<StrikeKoishi>(PileType.Hand);
            CardModel a = await Bench.Give<KoishiImpulse>(PileType.Draw), b = await Bench.Give<KoishiMindEcho>(PileType.Draw);
            await CardPileCmd.Add(a, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Add(b, PileType.Draw, CardPilePosition.Top);
            await Played(card);
            Hand("the Unconscious ones, and the hand of before", kept, b, a);
            Report.Equal("discarded, with the card", up ? 4 : 3, Bench.Pile(PileType.Discard));
        });
        await Play<KoishiRecollection>("It Comes Back to Me", 1, new(), new(), async (card, up) =>
        {
            List<CardModel> cards = [];
            for (int i = 0; i < 4; i++)
            {
                cards.Add(await Bench.Give<KoishiImpulse>(PileType.Discard));
            }
            await Bench.Give<StrikeKoishi>(PileType.Discard);
            Bench.Selector.Next = (options, min, max) =>
            {
                Report.Equal("from none to all of them", (0, up ? 3 : 2), (min, max));
                Report.Check("only Unconscious cards", options.SequenceEqual(cards));
                return options.Take(max);
            };
            await Played(card);
            Hand("back in hand", [.. cards.Take(up ? 3 : 2)]);
            Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type);
        });
        await Play<KoishiRecollection>("It Comes Back to Me, 9 other cards in hand", 1, new(), new(), async (card, up) =>
        {
            for (int i = 0; i < 9; i++)
            {
                await Bench.Give<DefendKoishi>(PileType.Hand);
                await Bench.Give<KoishiImpulse>(PileType.Discard);
            }
            await Played(card);
            Report.Equal("only one fits", (10, 8), (Bench.Pile(PileType.Hand), Bench.Pile(PileType.Discard)));
        });
        await Play<KoishiHandfulOfPebbles>("Handful of Pebbles", 1, new(), new(), async (card, up) =>
        {
            await Played(card);
            IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
            Report.Check("three Little Pebbles which exhaust",
                hand.Count == 3 && hand.All(c => c is KoishiPebbles && c.IsUpgraded == up && c.Keywords.Contains(CardKeyword.Exhaust) && Instinct.IsUnconscious(c)));
        });
        await Both("Handful of Pebbles until the end of the turn", async up =>
        {
            await Ready(1);
            await Played(await Bench.Give<KoishiHandfulOfPebbles>(PileType.Hand, up));
            await Bench.EndTurn();
            Report.Equal("3 + 4 + 5, or 5 + 6 + 7", up ? 18 : 12, Bench.Lost(s_target));
            Report.Equal("all exhausted", 3, Bench.Pile(PileType.Exhaust));
        });
        await Play<KoishiEyesShut>("Eyes Shut", 1, new(Block: 9), new(Block: 12), async (card, up) =>
        {
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<StrikeKoishi>(PileType.Hand);
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Played(card);
        });
        await Play<KoishiEyesShut>("Eyes Shut, no Unconscious card", 1, new(Block: 5), new(Block: 6), async (card, up) => await Played(card));
        // Sans allié ici : l'effet seul. À deux joueurs, voir multi-allies.
        await Play<KoishiForgottenPresence>("Forgotten Presence", 0, new(Block: 9), new(Block: 13), async (card, up) =>
        {
            await CardTests.PlayOn(card, Bench.Hero);
            Report.Equal("one more card next turn", 1, Bench.Amount<DrawCardsNextTurnPower>(Bench.Hero));
        });
        await Play<KoishiConferenceCall>("Conference Call", 1, new(Block: 4), new(Block: 7), async (card, up) =>
        {
            CardModel drawn = PileType.Draw.GetPile(Bench.Me).Cards[0];
            await Played(card);
            Hand("one drawn", drawn);
        });
        await Play<KoishiSelectiveAmnesia>("Selective Amnesia", 0, new(), new(), async (card, up) =>
        {
            (CardModel a, CardModel b, CardModel c) = await Three();
            List<CardModel> drawn = PileType.Draw.GetPile(Bench.Me).Cards.Take(up ? 2 : 1).ToList();
            Choose(b);
            await Played(card);
            Hand("one exhausted, then the draw", [a, c, .. drawn]);
            Report.Equal("exhausted", PileType.Exhaust, b.Pile?.Type);
            Report.Equal("exhausted itself", PileType.Exhaust, card.Pile?.Type);
        });
        await Play<KoishiSelectiveAmnesia>("Selective Amnesia, empty hand", 0, new(), new(), async (card, up) =>
        {
            await Played(card);
            Report.Equal("drawn anyway", up ? 2 : 1, Bench.Pile(PileType.Hand));
        });
        await Both("Think of Nothing", async up =>
        {
            foreach (int energy in new[] { 3, 0 })
            {
                await Ready(energy);
                await PowerCmd.Apply<DexterityPower>(Bench.Ctx, Bench.Hero, 1, Bench.Hero, null);
                CardModel card = await Bench.Give<KoishiDoNothing>(PileType.Hand, up), impulse = await Bench.Give<KoishiRightBehindYou>(PileType.Hand);
                int turn = Bench.Me.PlayerCombatState!.TurnNumber;
                await Played(card);
                await Bench.WaitUntil(() => Bench.Me.PlayerCombatState?.TurnNumber == turn + 1 && Bench.Me.PlayerCombatState.Phase == PlayerTurnPhase.Play, 30, "the turn ended by itself");
                await Bench.Settle();
                Plays($"{energy} energy: the sequence follows", card, impulse);
                Report.Equal($"{energy} energy: Block with 1 Dexterity", energy * (up ? 6 : 5), s_end.Block);
                Report.Equal($"{energy} energy: still turned into Instinct", energy, Instinct.LastSequence(Bench.Me)!.UnspentEnergy);
            }
        });
    }

    private static async Task Powers()
    {
        await Test("Empty Mind", async () =>
        {
            await TwoCopies<KoishiEmptyMind>(4);
            await Bench.EndTurn();
            Report.Equal("2 energy left: 6 + 8", 14, s_end.Block);
            await PlayerCmd.SetEnergy(1, Bench.Me);
            await Bench.EndTurn();
            Report.Equal("1 energy left", 0, s_end.Block);
            await Bench.EndTurn();
            Report.Equal("3 energy left", 14, s_end.Block);
        });
        await Test("Palace of the Earth Spirits", async () =>
        {
            CardModel upgraded = (await TwoCopies<KoishiEarthSpiritsPalace>(5)).Upgraded;
            Report.Check("Innate once upgraded", upgraded.Keywords.Contains(CardKeyword.Innate));
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            Report.Equal("nothing for an ordinary card", 0, Bench.Hero.Block);
            (await Bench.Give<KoishiPebbles>(PileType.Hand)).BaseReplayCount = 1;
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("3 plays, replay included: 3 x 4", 12, s_end.Block);
        });
        await Test("Secret Garden", async () =>
        {
            CardModel upgraded = (await TwoCopies<KoishiSecretGarden>(5)).Upgraded;
            Report.Check("Innate once upgraded", upgraded.Keywords.Contains(CardKeyword.Innate));
            for (int turn = 1; turn <= 2; turn++)
            {
                await Bench.EndTurn();
                IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
                Report.Check($"turn {turn}: two pebbles at the far left, then the draw",
                    hand.Count == 7 && hand.Take(2).All(c => c is KoishiPebbles { IsUpgraded: false } && c.Keywords.Contains(CardKeyword.Exhaust)) && hand.Skip(2).All(c => c is StrikeKoishi));
            }
            Report.Equal("the first two are exhausted", 2, Bench.Pile(PileType.Exhaust));
        });
        await Test("Butterfly Mind", async () =>
        {
            await TwoCopies<KoishiButterflyMind>(5, cost: 2, upgradedCost: 1);
            for (int turn = 1; turn <= 2; turn++)
            {
                List<CardModel> drawn = [];
                Bench.Selector.Next = (options, _, _) =>
                {
                    drawn = drawn.Count == 0 ? options : drawn;
                    return [options[^1]];
                };
                await Bench.EndTurn();
                // La dernière part à gauche, puis celle qui est alors la dernière.
                Hand($"turn {turn}: 7 drawn, two to the far left", [drawn[5], drawn[6], .. drawn.Take(5)]);
                Report.Equal($"turn {turn}: cards drawn", 7, drawn.Count);
            }
        });
        await Test("Train of Thought", async () =>
        {
            await TwoCopies<KoishiTrainOfThought>(5);
            await Bench.Give<KoishiSmoothPebble>(PileType.Hand);
            await Bench.Give<KoishiSmoothPebble>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("two cards", new(), s_end with { Block = 0 });
            for (int turn = 1; turn <= 2; turn++)
            {
                int before = Bench.Lost(s_target);
                (await Bench.Give<KoishiSmoothPebble>(PileType.Hand)).BaseReplayCount = 3;
                await Bench.Give<KoishiSmoothPebble>(PileType.Hand);
                await Bench.EndTurn();
                Report.Equal($"turn {turn}: two cards, one replayed", before, Bench.Lost(s_target));
                for (int i = 0; i < 4; i++)
                {
                    (await Bench.Give<KoishiSmoothPebble>(PileType.Hand)).BaseReplayCount = i == 2 ? 1 : 0;
                }
                await Bench.EndTurn();
                Report.Equal($"turn {turn}: once at the third: 8 + 11 to everyone", (before + 19, before + 19), (Bench.Lost(s_target), Bench.Lost(s_other)));
            }
        });
        await Test("Buried Love", async () =>
        {
            await TwoCopies<KoishiEmbersOfLove>(5);
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            Report.Equal("an ordinary Attack", 6, Bench.Lost(s_target));
            await Bench.Give<KoishiDanmakuParanoia>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("2 + 3 more for each of 3 hits", 6 + 3 * (3 + 5), Bench.Lost(s_target));
        });
        await Test("Nonchalance", async () =>
        {
            await TwoCopies<KoishiNonchalance>(4);
            await Bench.EndTurn();
            Report.Equal("2 energy left: 1 + 2 more cards", 8, Bench.Pile(PileType.Hand));
            await PlayerCmd.SetEnergy(1, Bench.Me);
            await Bench.EndTurn();
            Report.Equal("1 energy left", 5, Bench.Pile(PileType.Hand));
        });
        await Test("Out of Sight", async () =>
        {
            await TwoCopies<KoishiOutOfSight>(2);
            for (int turn = 1; turn <= 2; turn++)
            {
                await Bench.Give<KoishiSubterraneanRose>(PileType.Hand);
                await Bench.Give<KoishiSubterraneanRose>(PileType.Hand);
                await PlayerCmd.SetEnergy(0, Bench.Me);
                await Bench.EndTurn();
                Report.Equal($"turn {turn}: 6 + 9 for the first one only", 15, s_end.Block);
            }
            await Bench.Give<KoishiSubterraneanRose>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("nothing when it plays", 0, s_end.Block);
        });
        await Test("Mary's Call", async () =>
        {
            await TwoCopies<KoishiMaryCalls>(5);
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("after the sequence", 9, s_end.Damage);
            Report.Equal("3 + 3", 9 + 6, Bench.Lost(s_target));
            await Bench.EndTurn();
            Report.Equal("then 5 + 6", 15 + 11, Bench.Lost(s_target));
            Report.Equal("each copy has its own", "7, 9", string.Join(", ", Bench.Hero.Powers.OfType<KoishiMaryCallsPower>().Select(power => power.Amount)));
            await Bench.Play(await Bench.Give<StrikeKoishi>(PileType.Hand), s_other);
            await Bench.EndTurn();
            Report.Equal("follows the target", (26, 6 + 16), (Bench.Lost(s_target), Bench.Lost(s_other)));
        });
    }

    /// <summary>Joue un exemplaire de base et un amélioré, avec cette énergie au départ.</summary>
    private static async Task<(CardModel Normal, CardModel Upgraded)> TwoCopies<T>(int energy, int cost = 1, int upgradedCost = 1) where T : CardModel
    {
        await Ready(energy);
        for (int i = 0; i < 20; i++)
        {
            await Bench.Give<StrikeKoishi>(PileType.Draw);
        }
        CardModel normal = await Bench.Give<T>(PileType.Hand), upgraded = await Bench.Give<T>(PileType.Hand, upgraded: true);
        await Played(normal);
        await Played(upgraded);
        Report.Equal("energy left", energy - cost - upgradedCost, Bench.Me.PlayerCombatState!.Energy);
        return (normal, upgraded);
    }

    private static async Task Both(string name, Func<bool, Task> body)
    {
        await Test(name, () => body(false));
        await Test(name + "+", () => body(true));
    }

    /// <summary>Les cartes jouées depuis l'appel précédent, ou depuis Ready.</summary>
    private static void Plays(string what, params CardModel[] expected)
    {
        Report.Check(what, s_plays.Select(play => play.Card).SequenceEqual(expected), string.Join(", ", s_plays.Select(play => play.Card.Id.Entry)));
        s_plays.Clear();
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeSideTurnEnd))]
    private static class NoteEnd
    {
        private static void Prefix(CombatSide side)
        {
            if (side == CombatSide.Player && s_target is not null)
            {
                s_end = Now();
            }
        }
    }
}
