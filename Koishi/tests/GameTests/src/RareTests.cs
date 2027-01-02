using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Cards;

namespace KoishiTest;

/// <summary>Les cartes rares et anciennes, et leurs pouvoirs.</summary>
public static partial class EffectTests
{
    /// <summary>L'état du combat une fois les effets de fin de tour passés, avant le tour des ennemis.</summary>
    private static Effect s_after = new();

    /// <summary>Lit un pouvoir après la séquence, avant qu'il ne baisse ou ne parte.</summary>
    private static Action? s_onEnd;

    public static async Task RunRare()
    {
        await Bench.StartRun();
        await Bench.Fight();
        Report.TakeErrors();
        await RareUnconscious();
        await RareSequences();
        await RareConscious();
        await RarePowers();
    }

    private static async Task RareUnconscious()
    {
        Func<Task> impulse = () => Bench.Give<KoishiImpulse>(PileType.Hand);
        Func<Task> strike = () => Bench.Give<StrikeKoishi>(PileType.Hand);
        Func<Task> two = async () => { await impulse(); await impulse(); };

        await EndTurn<KoishiHatedPhilosophy>("alone", new(24), new(32), energy: 3);
        await EndTurn<KoishiHatedPhilosophy>("2 Instinct left after two cards", new(24), new(32), left: two, energy: 3);
        await EndTurn<KoishiAncestorsBedside>("alone", new(4, Other: 4), new(5, Other: 5));
        await EndTurn<KoishiAncestorsBedside>("third", new(12, Other: 12), new(15, Other: 15), left: two);
        await EndTurn<KoishiAncestorsBedside>("second, replayed", new(16, Other: 16), new(20, Other: 20), left: impulse, replay: true);
        await EndTurn<KoishiRoseHell>("1 Instinct", new(8), new(11), energy: 0);
        await EndTurn<KoishiRoseHell>("2 Instinct left", new(16), new(22), left: impulse, energy: 2);
        await EndTurn<KoishiRoseHell>("6 Instinct, replayed", new(96), new(132), replay: true);
        await EndTurn<KoishiSubconsciousGenetics>("", new(10), new(10), after: card => Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type));
        await EndTurn<KoishiSubconsciousGenetics>("replayed", new(22), new(23), replay: true);
        await EndTurn<KoishiPerfectMindControl>("", new(20), new(25));
        await EndTurn<KoishiConfinedInnocent>("alone", new(30), new(39));
        await EndTurn<KoishiConfinedInnocent>("with an ordinary card", new(30), new(39), left: strike);
        await EndTurn<KoishiConfinedInnocent>("the last one is not the only one", new(10), new(13), left: impulse);
        await EndTurn<KoishiConfinedInnocent>("replayed", new(60), new(78), replay: true);
        await EndTurn<KoishiSealedHeart>("", new(Block: 15), new(Block: 20));
        await EndTurn<KoishiRoseOfTheDeep>("alone", new(12), new(16), energy: 0);
        await EndTurn<KoishiRoseOfTheDeep>("after a played card", new(24), new(32), left: impulse, energy: 0);
        await EndTurn<KoishiRoseOfTheDeep>("after a card left in hand", new(12), new(16), left: strike, energy: 0);
    }

    private static async Task RareSequences()
    {
        await Both("Hated Philosophy too expensive", async up =>
        {
            await Ready(2);
            await Bench.Give<KoishiHatedPhilosophy>(PileType.Hand, up);
            CardModel free = await Bench.Give<KoishiPebbles>(PileType.Hand);
            Report.Equal("forecast", "4 False, 0 True", string.Join(", ", Instinct.Forecast(Bench.Me).Select(f => $"{f.Cost} {f.Plays}")));
            await Bench.EndTurn();
            Plays("4 for 3", free);
            await Ready(2);
            free = await Bench.Give<KoishiPebbles>(PileType.Hand);
            CardModel card = await Bench.Give<KoishiHatedPhilosophy>(PileType.Hand, up);
            Report.Equal("forecast", "0 True, 3 True", string.Join(", ", Instinct.Forecast(Bench.Me).Select(f => $"{f.Cost} {f.Plays}")));
            await Bench.EndTurn();
            Plays("3 for 3", free, card);
        });
        await Both("Rose Hell without Instinct", async up =>
        {
            await Ready(0);
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiRoseHell>(PileType.Hand, up);
            await Bench.EndTurn();
            Plays("skipped", first);
            await Ready(4);
            CardModel rose = await Bench.Give<KoishiRoseHell>(PileType.Hand, up), free = await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.EndTurn();
            Plays("it takes everything", rose, free);
            Report.Equal("nothing left", 0, Instinct.LastSequence(Bench.Me)!.Remaining);
        });
        await Both("Subconscious Genetics for the rest of the run", async up =>
        {
            await Ready(5);
            CardModel inDeck = Bench.Run.CreateCard(ModelDb.Card<KoishiSubconsciousGenetics>(), Bench.Me);
            if (up)
            {
                CardCmd.Upgrade(inDeck);
            }
            await CardPileCmd.Add(inDeck, PileType.Deck);
            int step = up ? 3 : 2;
            for (int fight = 1; fight <= 2; fight++)
            {
                await Ready(5);
                KoishiSubconsciousGenetics card = await Bench.Give<KoishiSubconsciousGenetics>(PileType.Hand, up);
                card.DeckVersion = inDeck;
                await Bench.EndTurn();
                Report.Equal($"play {fight}: the card of the deck", 10 + fight * step, inDeck.DynamicVars.Damage.IntValue);
            }
            CardModel loaded = CardModel.FromSerializable(inDeck.ToSerializable());
            Report.Equal("kept by the save", 10 + 2 * step, loaded.DynamicVars.Damage.IntValue);
            CardCmd.Downgrade(inDeck);
            Report.Equal("kept when downgraded", 10 + 2 * step, inDeck.DynamicVars.Damage.IntValue);
            await CardPileCmd.RemoveFromDeck(inDeck);
        });
        await Both("Perfect Mind Control", async up =>
        {
            await Ready(5);
            await Bench.Give<KoishiPerfectMindControl>(PileType.Hand, up);
            int strength = 0;
            s_onEnd = () => strength = Bench.Amount<StrengthPower>(s_target);
            await Bench.EndTurn();
            Report.Equal("Strength during its turn", up ? -11 : -8, strength);
            Report.Check("given back after its turn", Bench.Amount<StrengthPower>(s_target) >= 0 && s_target.GetPower<KoishiPerfectMindControlPower>() is null);
        });
        await Both("Erased Presence", async up =>
        {
            await Ready(up ? 1 : 2);
            CardModel card = await Bench.Give<KoishiErasedPresence>(PileType.Hand, up);
            int intangible = 0;
            s_onEnd = () => intangible = Bench.Amount<IntangiblePower>(Bench.Hero);
            await Bench.EndTurn();
            Plays("played", card);
            Report.Equal("Intangible during the turn of the enemies", 1, intangible);
            Report.Equal("all the Instinct", 0, Instinct.LastSequence(Bench.Me)!.Remaining);
            Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type);
            await Ready(up ? 0 : 1);
            await Bench.Give<KoishiErasedPresence>(PileType.Hand, up);
            await Bench.EndTurn();
            Plays("one Instinct short");
        });
        await Both("Sealed Heart keeps the Block", async up =>
        {
            foreach (bool left in new[] { false, true })
            {
                await Ready(5);
                if (left)
                {
                    await Bench.Give<KoishiPebbles>(PileType.Hand);
                }
                await Bench.Give<KoishiSealedHeart>(PileType.Hand, up);
                int blur = 0;
                s_onEnd = () => blur = Bench.Amount<BlurPower>(Bench.Hero);
                await Bench.EndTurn();
                Report.Equal(left ? "after a played card" : "alone", left ? 1 : 0, blur);
            }
        });
        await Both("Rekindled Heart", async up =>
        {
            await Ready(0);
            CardModel heart = await Bench.Give<KoishiRekindledHeart>(PileType.Hand, up);
            List<CardModel> impulses = [];
            for (int i = 0; i < 5; i++)
            {
                impulses.Add(await Bench.Give<KoishiImpulse>(PileType.Hand));
            }
            await Bench.EndTurn();
            Plays("1 Instinct, then the gain", [heart, .. impulses.Take(up ? 4 : 3)]);
            Report.Equal("exhausted", PileType.Exhaust, heart.Pile?.Type);
        });
        await Both("Free Association", async up =>
        {
            await Ready(0);
            CardModel card = await Bench.Give<KoishiFreeAssociation>(PileType.Hand, up);
            List<CardModel> drawn = [];
            for (int i = 0; i < 4; i++)
            {
                CardModel pebble = await Bench.Give<KoishiPebbles>(PileType.Draw);
                await CardPileCmd.Add(pebble, PileType.Draw, CardPilePosition.Top);
                drawn.Insert(0, pebble);
            }
            await Bench.EndTurn();
            Plays("the cards drawn play too", [card, .. drawn.Take(up ? 3 : 2)]);
        });
    }

    private static async Task RareConscious()
    {
        await Play<KoishiActingOut>("Acting Out", 2, new(10 + 7), new(14 + 7), async (card, up) =>
        {
            CardModel strike = await Bench.Give<StrikeKoishi>(PileType.Hand), thorn = await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            CardModel other = await Bench.Give<KoishiSubterraneanRose>(PileType.Hand);
            await Played(card);
            Hand("the leftmost Unconscious card is gone", strike, other);
            Report.Equal("discarded", PileType.Discard, thorn.Pile?.Type);
        });
        await Play<KoishiActingOut>("Acting Out at the other enemy", 2, new(Other: 10 + 7), new(Other: 14 + 7), async (card, up) =>
        {
            await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            Report.Check("played", await Bench.Play(card, s_other));
        });
        await Play<KoishiActingOut>("Acting Out, no Unconscious card", 2, new(10), new(14), async (card, up) => await Played(card));
        await Both("Acting Out kills its target", async up =>
        {
            await Ready(5);
            CardModel card = await Bench.Give<KoishiActingOut>(PileType.Hand, up);
            await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            await CreatureCmd.SetCurrentHp(s_target, 1);
            await Played(card);
            Report.Equal("the Unconscious card hits the other one", 7, Bench.Lost(s_other));
        });
        await Play<KoishiBlindSpot>("Blind Spot", 0, new(15, Other: 15), new(20, Other: 20), async (card, up) =>
        {
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel strike = await Bench.Give<StrikeKoishi>(PileType.Hand);
            Report.Check("refused with an ordinary card", !await Bench.Play(card));
            await CardCmd.Discard(Bench.Ctx, strike);
            await Played(card);
        });
        await Play<KoishiBlindSpot>("Blind Spot alone", 0, new(15, Other: 15), new(20, Other: 20), async (card, up) => await Played(card));
        await Play<KoishiStreamOfUnconsciousness>("Stream of Unconsciousness", 1, new(), new(), async (card, up) =>
        {
            for (int i = 0; i < 7; i++)
            {
                await Bench.Give<KoishiImpulse>(PileType.Draw);
            }
            await Played(card);
            IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
            Report.Check("only Unconscious cards", hand.Count == (up ? 6 : 4) && hand.All(Instinct.IsUnconscious), $"{hand.Count}");
            Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type);
        });
        await Play<KoishiStreamOfUnconsciousness>("Stream of Unconsciousness, two in the draw pile", 1, new(), new(), async (card, up) =>
        {
            await Bench.Give<KoishiImpulse>(PileType.Draw);
            await Bench.Give<KoishiImpulse>(PileType.Draw);
            await Bench.Give<KoishiImpulse>(PileType.Discard);
            await Played(card);
            Report.Equal("no shuffle", (2, 1), (Bench.Pile(PileType.Hand), Bench.Pile(PileType.Discard)));
        });
        await Both("Imaginary Friend", async up =>
        {
            await Ready(5);
            CardModel card = await Bench.Give<KoishiImaginaryDouble>(PileType.Hand, up);
            CardModel a = await Bench.Give<StrikeKoishi>(PileType.Hand), b = await Bench.Give<KoishiImpulse>(PileType.Hand, true);
            CardModel c = await Bench.Give<DefendKoishi>(PileType.Hand), d = await Bench.Give<KoishiPebbles>(PileType.Hand);
            Bench.Selector.Next = (options, _, _) =>
            {
                Report.Check("only Unconscious cards", options.SequenceEqual([b, d]));
                return [b];
            };
            await Played(card);
            IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
            Report.Check("a copy, upgrade included, to its right",
                hand.Count == 5 && hand[2] is KoishiImpulse { IsUpgraded: true } && hand.Where((_, i) => i != 2).SequenceEqual([a, b, c, d]),
                string.Join(", ", hand.Select(other => other.Id.Entry)));
            Report.Equal("energy left", up ? 5 : 4, Bench.Me.PlayerCombatState!.Energy);
            Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type);
        });
        await Both("Second Nature", async up =>
        {
            await Ready(5);
            CardModel card = await Bench.Give<KoishiSecondNature>(PileType.Hand, up);
            CardModel strike = await Bench.Give<StrikeKoishi>(PileType.Hand), defend = await Bench.Give<DefendKoishi>(PileType.Hand);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiDoNothing>(PileType.Hand);
            await Bench.Give<KoishiBlankOut>(PileType.Hand);
            await Bench.Give<KoishiEmptyMind>(PileType.Hand);
            await Bench.Give<KoishiForgottenPresence>(PileType.Hand);
            await Bench.Give(ModelDb.Card<Whirlwind>(), PileType.Hand);
            await Bench.Give(ModelDb.Card<Wound>(), PileType.Hand);
            Bench.Selector.Next = (options, _, _) =>
            {
                Report.Check("what it can change", options.SequenceEqual([strike, defend]), string.Join(", ", options.Select(other => other.Id.Entry)));
                return [strike];
            };
            await Played(card);
            Report.Equal("energy left", up ? 5 : 4, Bench.Me.PlayerCombatState!.Energy);
            Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type);
            Report.Check("Unconscious, and no longer played by hand", Instinct.IsUnconscious(strike) && !await Bench.Play(strike));
            Report.Check("its text says so", strike.GetDescriptionForPile(PileType.Hand).Contains("Unconscious"), strike.GetDescriptionForPile(PileType.Hand));
            await PlayerCmd.SetEnergy(0, Bench.Me);
            s_plays.Clear();
            await Bench.EndTurn();
            Report.Check("plays itself first, for nothing", s_plays.Count == 2 && s_plays[0].Card == strike);
            await Bench.Clear(0);
        });
        await Both("Second Nature on a card with a choice", async up =>
        {
            await Ready(1);
            await Played(await Bench.Give<KoishiSecondNature>(PileType.Hand, up), await Bench.Give<KoishiOnAWhim>(PileType.Hand));
            CardModel whim = PileType.Hand.GetPile(Bench.Me).Cards.Single(), pebble = await Bench.Give<KoishiPebbles>(PileType.Hand);
            Bench.Selector.Next = null;
            s_plays.Clear();
            await Bench.EndTurn();
            Plays("the turn still ends, in order", whim, pebble);
            Report.Equal("next hand", 5, Bench.Pile(PileType.Hand));
        });
        await Both("Blank Out", async up =>
        {
            foreach (int energy in new[] { 3, 0 })
            {
                await Ready(energy);
                CardModel card = await Bench.Give<KoishiBlankOut>(PileType.Hand, up), impulse = await Bench.Give<KoishiImpulse>(PileType.Hand);
                Report.Equal("Retain once upgraded", up, card.Keywords.Contains(CardKeyword.Retain));
                int turn = Bench.Me.PlayerCombatState!.TurnNumber;
                await Played(card);
                await Bench.WaitUntil(() => Bench.Me.PlayerCombatState?.TurnNumber == turn + 1 && Bench.Me.PlayerCombatState.Phase == PlayerTurnPhase.Play, 30, "the turn ended by itself");
                await Bench.Settle();
                Plays($"{energy} energy: the sequence follows", card, impulse);
                Report.Equal($"{energy} energy: back on the next turn", 3 + energy, Bench.Me.PlayerCombatState!.Energy);
                Report.Equal("exhausted", PileType.Exhaust, card.Pile?.Type);
            }
        });
        // Sans allié ici : l'effet seul. À deux joueurs, voir multi-rares.
        await Both("Shikigami of the Id", async up =>
        {
            await Ready(5);
            CardModel card = await Bench.Give<KoishiShikigamiOfTheId>(PileType.Hand, up);
            Report.Equal("cost", up ? 0 : 1, card.EnergyCost.GetAmountToSpend());
            Report.Equal("multiplayer only", CardMultiplayerConstraint.MultiplayerOnly, card.MultiplayerConstraint);
            await CardTests.PlayOn(card, Bench.Hero);
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            await Played(await Bench.Give<StrikeKoishi>(PileType.Hand));
            Report.Equal("the next card twice", 18, Bench.Lost(s_target));
        });
    }

    private static async Task RarePowers()
    {
        await Test("Echo of the Id", async () =>
        {
            await TwoCopies<KoishiEchoOfTheId>(5, cost: 3, upgradedCost: 2);
            for (int turn = 1; turn <= 2; turn++)
            {
                CardModel a = await Bench.Give<KoishiPebbles>(PileType.Hand), b = await Bench.Give<KoishiPebbles>(PileType.Hand), c = await Bench.Give<KoishiPebbles>(PileType.Hand);
                s_plays.Clear();
                await Bench.EndTurn();
                Plays($"turn {turn}: the first two, once more each", a, a, b, b, c);
            }
            await Ready(3);
            await Bench.Power<KoishiEchoOfTheIdPower>(Bench.Hero, 1);
            CardModel strike = await Bench.Give<StrikeKoishi>(PileType.Hand), first = await Bench.Give<KoishiImpulse>(PileType.Hand), last = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Played(strike);
            await Bench.EndTurn();
            Plays("one copy: not the ordinary card", strike, first, first, last);
            Report.Equal("paid once", 1, Instinct.LastSequence(Bench.Me)!.Remaining);
        });
        await Test("Bramble Swarm", async () =>
        {
            await TwoCopies<KoishiBrambleSwarm>(5, cost: 2, upgradedCost: 2);
            (await Bench.Give<KoishiPebbles>(PileType.Hand)).BaseReplayCount = 1;
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("3 plays, replay included: 3 x 5 to everyone", new(3 + 3 + 4 + 15, Other: 15), s_end);
        });
        await Test("Love of Embers", async () =>
        {
            await TwoCopies<KoishiLoveOfEmbers>(6, cost: 2, upgradedCost: 2);
            await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("2 energy left: 2 + 3 Strength, before the sequence", 7 + 5, s_end.Damage);
            await PlayerCmd.SetEnergy(1, Bench.Me);
            await Bench.EndTurn();
            Report.Equal("1 energy left: nothing more", 5, Bench.Amount<StrengthPower>(Bench.Hero));
        });
        await Test("Fixation", async () =>
        {
            CardModel upgraded = (await TwoCopies<KoishiFixation>(2)).Upgraded;
            Report.Check("Innate once upgraded", upgraded.Keywords.Contains(CardKeyword.Innate));
            CardModel played = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel a = await Bench.Give<KoishiImpulse>(PileType.Hand), strike = await Bench.Give<StrikeKoishi>(PileType.Hand), b = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.EndTurn();
            IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
            Report.Check("the two too expensive stay, then the draw", hand.Count == 7 && hand.Take(2).SequenceEqual([a, b]), string.Join(", ", hand.Select(card => card.Id.Entry)));
            Report.Equal("not the others", (PileType.Discard, PileType.Discard), (played.Pile?.Type, strike.Pile?.Type));
            await Bench.EndTurn();
            Report.Equal("they leave once played", 5, Bench.Pile(PileType.Hand));
        });
        await Test("Overflow", async () =>
        {
            await TwoCopies<KoishiOverflow>(5);
            await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("3 Instinct left of 4: 3 x (3 + 4)", (0, 21), (s_end.Block, s_after.Block));
            await PlayerCmd.SetEnergy(0, Bench.Me);
            await Bench.Give<KoishiStrayThorn>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("nothing left", 0, s_after.Block);
        });
        await Test("Full Bloom", async () =>
        {
            await TwoCopies<KoishiFullBloom>(3, cost: 2, upgradedCost: 1);
            foreach ((int count, int strength) in new[] { (3, 0), (4, 2), (4, 4) })
            {
                for (int i = 0; i < count; i++)
                {
                    (await Bench.Give<KoishiPebbles>(PileType.Hand)).BaseReplayCount = i == 0 ? 1 : 0;
                }
                await Bench.EndTurn();
                Report.Equal($"{count} cards, one replayed: Strength", strength, Bench.Amount<StrengthPower>(Bench.Hero));
            }
        });
        await Test("Hartmann's Youkai Girl", async () =>
        {
            await TwoCopies<KoishiHartmannsYoukaiGirl>(3, cost: 2, upgradedCost: 1);
            for (int i = 0; i < 3; i++)
            {
                await Bench.Give<KoishiPebbles>(PileType.Draw);
            }
            foreach (int found in new[] { 2, 1, 0 })
            {
                await Bench.EndTurn();
                IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
                Report.Check($"{found} found, then the draw", hand.Count == 5 + found && hand.Take(found).All(Instinct.IsUnconscious) && hand.Skip(found).All(card => card is StrikeKoishi),
                    string.Join(", ", hand.Select(card => card.Id.Entry)));
            }
        });
        await Test("Domino Effect", async () =>
        {
            await TwoCopies<KoishiDominoEffect>(5, cost: 2, upgradedCost: 2);
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            (await Bench.Give<KoishiPebbles>(PileType.Hand)).BaseReplayCount = 1;
            await Bench.Give<StrikeKoishi>(PileType.Hand);
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("5 + 7 once, for the second card only", new(3 + 4 + 4 + 5 + 12), s_end);
        });
        await Test("Silent Mind", async () =>
        {
            await TwoCopies<KoishiSilentMind>(7, cost: 2, upgradedCost: 2);
            await Bench.EndTurn();
            Report.Equal("3 energy left: 14 + 19 to everyone", new(33, Other: 33), s_end);
            await PlayerCmd.SetEnergy(2, Bench.Me);
            await Bench.EndTurn();
            Report.Equal("2 energy left", new(33, Other: 33), s_end);
        });
        await Test("Hat Trick", async () =>
        {
            await TwoCopies<KoishiHatTrick>(5);
            for (int turn = 1; turn <= 2; turn++)
            {
                await Bench.Give<DefendKoishi>(PileType.Hand);
                int before = Bench.Hero.Block;
                await Played(await Bench.Give<KoishiHatToss>(PileType.Hand));
                Report.Equal($"turn {turn}: 6 + 9 at the first move", 15, Bench.Hero.Block - before);
                await Played(await Bench.Give<KoishiOnAWhim>(PileType.Hand));
                Report.Equal($"turn {turn}: not at the second", 15, Bench.Hero.Block - before);
                await Bench.EndTurn();
            }
        });
        await Test("Unconscious Form", async () =>
        {
            await TwoCopies<KoishiUnconsciousForm>(3, cost: 2, upgradedCost: 1);
            (await Bench.Give<KoishiPebbles>(PileType.Hand)).BaseReplayCount = 1;
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            int strength = 0;
            s_onEnd = () => strength = Bench.Amount<StrengthPower>(Bench.Hero);
            await Bench.EndTurn();
            Report.Equal("4 Strength for each card, not for a replay", 8, strength);
            Report.Equal("3, then 3 + 4, then 4 + 4", 3 + 7 + 8, s_end.Damage);
            Report.Equal("until the end of the turn", 0, Bench.Amount<StrengthPower>(Bench.Hero));
        });
    }

    private static async Task Played(CardModel card, CardModel chosen)
    {
        Choose(chosen);
        await Played(card);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeSideTurnEnd))]
    private static class NoteAfterEnd
    {
        private static void Prefix(CombatSide side)
        {
            if (side == CombatSide.Player)
            {
                s_onEnd?.Invoke();
                s_onEnd = null;
            }
        }

        private static void Postfix(CombatSide side, ref Task __result)
        {
            if (side == CombatSide.Player && s_target is not null)
            {
                __result = Then(__result);
            }
        }

        private static async Task Then(Task hooks)
        {
            await hooks;
            s_after = Now();
        }
    }
}
