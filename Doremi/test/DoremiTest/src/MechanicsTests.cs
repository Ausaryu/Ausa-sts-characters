using MegaCrit.Sts2.Core.Models.Relics;

namespace DoremiTest;

/// <summary>Règles du Songe et du sommeil, vérifiées une par une dans un vrai combat.</summary>
public static class MechanicsTests
{
    private static Creature Foe => Bench.Enemies[0];
    private static Creature Other => Bench.Enemies[1];

    public static async Task Run()
    {
        await Bench.StartRun();
        await Test("starter relic", StarterRelic, clear: false);
        await Test("dream pile survives another mod", DreamPileGuarded);
        await Test("drowsy threshold", DrowsyThreshold);
        await Test("dozing outgoing damage", DozingOutgoing);
        await Test("dozing real enemy turn", DozingEnemyTurn);
        await Test("dozing incoming single hit", DozingIncoming);
        await Test("dozing multi-hit", DozingMultiHit);
        await Test("dozing AoE", DozingAoe);
        await Test("dozing ignores non-attack damage", DozingUnpowered);
        await Test("dozing hit through block", DozingBlocked);
        await Test("silent attack", SilentAttack);
        await Test("surplus re-dozes on wake", SurplusChain);
        await Test("night terror halves", NightTerror);
        await Test("night terror odd and one", NightTerrorOdd);
        await Test("night terror kills", NightTerrorKill);
        await Test("pavor", Pavor);
        await Test("sound sleep", SoundSleepTest);
        await Test("creeping dread, heavy eyelids", DrowsyModifiers);
        await Test("sleep debt", SleepDebtTest);
        await Test("fifo awaken", Fifo);
        await Test("awaken discount played", AwakenDiscountPlayed);
        await Test("awaken with full hand", FullHand);
        await Test("devour", Devour);
        await Test("sheep never awaken", SheepStay);
        await Test("dreamweaver", DreamweaverTest);
        await Test("wake-up call, creeping bullet, golden fleece", ReworkedCards);
        await Test("dream form", DreamFormTest);
        await Test("lucid dream", LucidDreamTest);
        await Test("falling dream, recurring dream, black sheep", AwakenEffects);
        await Test("dream self", DreamSelfTest);
        await Test("reverie", ReverieTest);
        await Test("dream world", DreamWorldTest);
        await Test("changed cards", ChangedCards);
        await Test("deep dreamer", DeepDreamerTest);
        await Test("turn powers", TurnPowers);
        await Test("combat end resets the Dreamscape", CombatEnd);
        await Test("ancient relics", AncientRelics);
    }

    private static async Task Test(string name, Func<Task> body, bool clear = true)
    {
        try
        {
            if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
            {
                await Bench.Fight();
            }
            if (clear)
            {
                await Bench.Clear();
                await Bench.Settle();
            }
            Report.TakeErrors();
            await body().WaitAsync(TimeSpan.FromSeconds(60));
        }
        catch (Exception e)
        {
            Report.Check(name, false, "exception " + e);
        }
        List<string> errors = Report.TakeErrors();
        Report.Check($"{name}: no error logged", errors.Count == 0, string.Join(" || ", errors));
    }

    private static Task Drowsy(Creature enemy, int amount) => Bench.Power<DrowsyPower>(enemy, amount);
    private static Task Terror(Creature enemy, int amount) => Bench.Power<NightTerrorPower>(enemy, amount);
    private static Task Doze(Creature enemy) => SleepCmd.DozeOff(Bench.Ctx, enemy, Bench.Doremy, null);
    private static bool Dozing(Creature enemy) => SleepCmd.IsDozing(enemy);
    private static int Cost(CardModel card) => card.EnergyCost.GetAmountToSpend();
    private static bool InHand(CardModel card) => card.Pile?.Type == PileType.Hand;

    private static async Task FillDraw(int count = 12)
    {
        for (int i = 0; i < count; i++)
        {
            await Bench.Give<DefendDoremi>(PileType.Draw);
        }
    }

    private static Task StarterRelic()
    {
        Report.Check("starter relic is Nightcap", Bench.Me.Relics.Any(r => r is Nightcap));
        Report.Equal("turn 1: 3 sheep stay in the Dreamscape", 3, DreamCmd.CountSheep(Bench.Me));
        Report.Equal("turn 1: no sheep awakened", 0, PileType.Hand.GetPile(Bench.Me).Cards.Count(c => c is Sheep));
        Report.Equal("turn 1: hand is 5 drawn", 5, Bench.Pile(PileType.Hand));
        return Task.CompletedTask;
    }

    /// <summary>Un autre mod (Newcomer) crée lui-même la liste des piles, sans celles de BaseLib : le Songe doit y revenir.</summary>
    private static Task DreamPileGuarded()
    {
        var state = Bench.Me.PlayerCombatState!;
        var field = HarmonyLib.AccessTools.Field(state.GetType(), "_piles");
        object? before = field.GetValue(state);
        field.SetValue(state, new CardPile[] { state.Hand, state.DrawPile, state.DiscardPile, state.ExhaustPile, state.PlayPile });
        Report.Equal("Dreamscape put back in the pile list", 1, state.AllPiles.Count(p => p.Type == DreamPile.Dream));
        Report.Equal("Dreamscape not added twice", 1, state.AllPiles.Count(p => p.Type == DreamPile.Dream));
        field.SetValue(state, before);
        return Task.CompletedTask;
    }

    private static async Task DrowsyThreshold()
    {
        await Drowsy(Foe, 9);
        Report.Check("9 Drowsy: awake", !Dozing(Foe));
        await Drowsy(Foe, 4);
        Report.Check("13 Drowsy: Dozing", Dozing(Foe));
        Report.Equal("13 Drowsy: surplus kept", 3, Bench.Amount<DrowsyPower>(Foe));
        await Drowsy(Foe, 12);
        Report.Equal("Drowsy stacks while Dozing", 15, Bench.Amount<DrowsyPower>(Foe));
        await Drowsy(Other, 10);
        Report.Check("exactly 10: Dozing", Dozing(Other));
        Report.Equal("exactly 10: no Drowsy left", 0, Bench.Amount<DrowsyPower>(Other));
    }

    private static async Task DozingOutgoing()
    {
        await CreatureCmd.Damage(Bench.Ctx, Bench.Doremy, 10, ValueProp.Move, Foe);
        Report.Equal("awake enemy deals 10", 10, Bench.Lost(Bench.Doremy));
        await Doze(Foe);
        await CreatureCmd.Damage(Bench.Ctx, Bench.Doremy, 10, ValueProp.Move, Foe);
        Report.Equal("Dozing enemy deals 5", 15, Bench.Lost(Bench.Doremy));
        Report.Check("attacking does not wake it", Dozing(Foe));
    }

    private static async Task DozingEnemyTurn()
    {
        await Bench.Fight();
        await Bench.Clear();
        await FillDraw();
        await Terror(Foe, 10);
        await Doze(Foe);
        await Bench.EndTurn();
        Report.Equal("Nibbit slice (6) halved on its real turn", 3, Bench.Lost(Bench.Doremy));
        Report.Check("wakes at the end of its turn", !Dozing(Foe));
        Report.Equal("natural wake triggers Night Terror", 10, Bench.Lost(Foe));
        Report.Equal("then halves it", 5, Bench.Amount<NightTerrorPower>(Foe));
    }

    private static async Task DozingIncoming()
    {
        await Doze(Foe);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("Strike on Dozing deals 12", 12, Bench.Lost(Foe));
        Report.Check("Strike wakes", !Dozing(Foe));
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("next Strike deals 6", 18, Bench.Lost(Foe));
    }

    private static async Task DozingMultiHit()
    {
        await Bench.Give<Sheep>(DreamPile.Dream);
        await Bench.Give<Sheep>(DreamPile.Dream);
        await Doze(Foe);
        await Bench.Play(await Bench.Give<ThunderingHerd>(PileType.Hand));
        Report.Equal("Thundering Herd 3x5 doubles only the first", 20, Bench.Lost(Foe));
    }

    private static async Task DozingAoe()
    {
        await Doze(Foe);
        await Doze(Other);
        await Bench.Play(await Bench.Give<UltramarineLunatic>(PileType.Hand));
        Report.Equal("AoE 3x5 on Dozing: first enemy", 20, Bench.Lost(Foe));
        Report.Equal("AoE 3x5 on Dozing: second enemy", 20, Bench.Lost(Other));
        Report.Check("both awake", !Dozing(Foe) && !Dozing(Other));
    }

    private static async Task DozingUnpowered()
    {
        await Doze(Foe);
        await CreatureCmd.Damage(Bench.Ctx, Foe, 10, ValueProp.Unpowered, Bench.Doremy);
        Report.Equal("unpowered damage not doubled", 10, Bench.Lost(Foe));
        Report.Check("unpowered damage does not wake", Dozing(Foe));
    }

    private static async Task DozingBlocked()
    {
        await Doze(Foe);
        Foe.GainBlockInternal(50);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("blocked Strike still doubled", 38, Foe.Block);
        Report.Check("fully blocked attack wakes", !Dozing(Foe));
    }

    private static async Task SilentAttack()
    {
        await Terror(Foe, 6);
        await Doze(Foe);
        await Bench.Play(await Bench.Give<Tiptoe>(PileType.Hand));
        Report.Equal("Tiptoe: two doubled hits on a dozing enemy", 28, Bench.Lost(Foe));
        Report.Check("Tiptoe does not wake", Dozing(Foe));
        await Bench.Play(await Bench.Give<KissGoodnight>(PileType.Hand));
        Report.Equal("Kiss Goodnight doubled too", 58, Bench.Lost(Foe));
        Report.Check("Kiss Goodnight does not wake", Dozing(Foe));
        Report.Equal("Night Terror untouched", 6, Bench.Amount<NightTerrorPower>(Foe));
    }

    private static async Task SurplusChain()
    {
        await Doze(Foe);
        await Drowsy(Foe, 12);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Check("12 surplus: dozes again right after waking", Dozing(Foe));
        Report.Equal("surplus consumed", 2, Bench.Amount<DrowsyPower>(Foe));
        Report.Equal("only one hit", 12, Bench.Lost(Foe));
    }

    private static async Task NightTerror()
    {
        await Terror(Foe, 9);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("no trigger while awake", 6, Bench.Lost(Foe));
        await Doze(Foe);
        Foe.GainBlockInternal(100);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("wake: loses 9 HP through block", 15, Bench.Lost(Foe));
        Report.Equal("9 halves to 4", 4, Bench.Amount<NightTerrorPower>(Foe));
    }

    private static async Task NightTerrorOdd()
    {
        await Terror(Foe, 1);
        await Doze(Foe);
        await SleepCmd.WakeUp(Bench.Ctx, Foe);
        Report.Equal("1 Night Terror: loses 1 HP", 1, Bench.Lost(Foe));
        Report.Check("1 Night Terror: gone after", !Foe.HasPower<NightTerrorPower>());
    }

    private static async Task NightTerrorKill()
    {
        Creature foe = Foe;
        await CreatureCmd.SetCurrentHp(foe, 20);
        await Terror(foe, 30);
        await Doze(foe);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand), foe);
        Report.Check("Night Terror kills on wake", foe.IsDead);
        Report.Check("combat goes on with the other enemy", CombatManager.Instance.IsInProgress);
        await Bench.Fight();
    }

    private static async Task SoundSleepTest()
    {
        await Bench.Play(await Bench.Give<SoundSleep>(PileType.Hand));
        await Terror(Foe, 8);
        await Doze(Foe);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("Sound Sleep: both Strikes deal 12, no Terror", 24, Bench.Lost(Foe));
        Report.Check("Sound Sleep: Attacks don't wake", Dozing(Foe));
    }

    private static async Task Pavor()
    {
        await Bench.Play(await Bench.Give<PavorNocturnus>(PileType.Hand));
        await Terror(Foe, 8);
        await Doze(Foe);
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("Pavor: Strike 12 + Terror 8", 20, Bench.Lost(Foe));
        Report.Equal("Pavor keeps Night Terror", 8, Bench.Amount<NightTerrorPower>(Foe));
    }

    private static async Task DrowsyModifiers()
    {
        await Bench.Play(await Bench.Give<CreepingDread>(PileType.Hand));
        await Bench.Play(await Bench.Give<HeavyEyelids>(PileType.Hand));
        await Bench.Play(await Bench.Give<SleepyPowder>(PileType.Hand));
        Report.Equal("Sleepy Powder 4 + 1 Heavy Eyelids", 5, Bench.Amount<DrowsyPower>(Foe));
        Report.Equal("Creeping Dread applies 2 Night Terror", 2, Bench.Amount<NightTerrorPower>(Foe));
    }

    private static async Task SleepDebtTest()
    {
        await Drowsy(Foe, 8);
        await Drowsy(Other, 7);
        await Bench.Play(await Bench.Give<SleepDebt>(PileType.Hand));
        Report.Check("threshold 8: enemy at 8 dozes at once", Dozing(Foe));
        Report.Equal("threshold 8 consumed", 0, Bench.Amount<DrowsyPower>(Foe));
        Report.Check("enemy at 7 stays awake", !Dozing(Other));
        for (int i = 0; i < 4; i++)
        {
            await Bench.Power<SleepDebtPower>(Bench.Doremy, 2);
        }
        Report.Equal("threshold never under 4", 4, SleepCmd.Threshold(Bench.Combat));
    }

    private static async Task Fifo()
    {
        await FillDraw();
        CardModel first = await Bench.Give<RamCharge>(DreamPile.Dream);
        CardModel second = await Bench.Give<IndigoWave>(DreamPile.Dream);
        CardModel third = await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.EndTurn();
        Report.Check("turn A: oldest awakens", InHand(first));
        Report.Check("turn A: only one awakens", !InHand(second) && !InHand(third) && DreamCmd.Count(Bench.Me) == 2);
        Report.Equal("awakened card costs 1 less", 1, Cost(first));
        Report.Equal("5 cards still drawn", 6, Bench.Pile(PileType.Hand));
        await Bench.EndTurn();
        Report.Check("turn B: second awakens", InHand(second) && !InHand(third));
        Report.Equal("discount gone next turn", 2, Cost(first));
        await Bench.EndTurn();
        Report.Check("turn C: third awakens", InHand(third));
        Report.Equal("1-cost card costs 0", 0, Cost(third));
        await Bench.EndTurn();
        Report.Equal("empty Dreamscape: nothing happens", 0, DreamCmd.Count(Bench.Me));
    }

    private static async Task AwakenDiscountPlayed()
    {
        CardModel card = await Bench.Give<RamCharge>(DreamPile.Dream);
        await DreamCmd.Awaken(Bench.Ctx, card);
        await PlayerCmd.SetEnergy(3, Bench.Me);
        await Bench.Play(card);
        Report.Equal("playing the awakened 2-cost spends 1", 2, Bench.Me.PlayerCombatState!.Energy);
        Report.Equal("discount gone once played", 2, Cost(card));
        CardModel zero = await Bench.Give<ButterflyNeedle>(DreamPile.Dream);
        await DreamCmd.Awaken(Bench.Ctx, zero);
        Report.Equal("0-cost stays at 0", 0, Cost(zero));
        await Bench.Play(zero);
        Report.Check("Butterfly Needle returns to the Dreamscape", zero.Pile?.Type == DreamPile.Dream);
    }

    private static async Task FullHand()
    {
        for (int i = 0; i < 10; i++)
        {
            await Bench.Give<DefendDoremi>(PileType.Hand);
        }
        CardModel card = await Bench.Give<BlackSheep>(DreamPile.Dream);
        await DreamCmd.AwakenNext(Bench.Ctx, Bench.Me, 1);
        await Bench.Settle();
        Report.Equal("hand still 10", 10, Bench.Pile(PileType.Hand));
        Report.Check("awakened card goes to the discard pile", card.Pile?.Type == PileType.Discard, $"in {card.Pile?.Type}");
        Report.Equal("Dreamscape empty", 0, DreamCmd.Count(Bench.Me));
    }

    private static async Task Devour()
    {
        CardModel sheep = await Bench.Give<Sheep>(DreamPile.Dream);
        CardModel plus = await Bench.Give<Sheep>(DreamPile.Dream, upgraded: true);
        CardModel strike = await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Give<DefendDoremi>(DreamPile.Dream);
        await Bench.Play(await Bench.Give<BakuCrunch>(PileType.Hand));
        Report.Check("Devoured cards are exhausted", new[] { sheep, plus, strike }.All(c => c.Pile?.Type == PileType.Exhaust));
        Report.Equal("sheep give 4 + 5 Block", 9, Bench.Doremy.Block);
        Report.Equal("Baku Crunch 12 + 3x4", 24, Bench.Lost(Foe));
        Report.Equal("one card left", 1, DreamCmd.Count(Bench.Me));
        Bench.Selector.Next = (_, _, _) => [];
        await Bench.Play(await Bench.Give<BakuCrunch>(PileType.Hand));
        Report.Equal("choosing nothing is allowed", 36, Bench.Lost(Foe));
        Report.Equal("nothing Devoured", 1, DreamCmd.Count(Bench.Me));
    }

    private static async Task SheepStay()
    {
        CardModel sheep = await Bench.Give<Sheep>(DreamPile.Dream);
        CardModel strike = await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await DreamCmd.AwakenNext(Bench.Ctx, Bench.Me, 1);
        Report.Check("the card behind the sheep awakens", InHand(strike), $"in {strike.Pile?.Type}");
        Report.Check("the sheep stays in the Dreamscape", sheep.Pile?.Type == DreamPile.Dream, $"in {sheep.Pile?.Type}");
        await Bench.Play(await Bench.Give<MorningLight>(PileType.Hand));
        Report.Check("Morning Light leaves sheep too", sheep.Pile?.Type == DreamPile.Dream, $"in {sheep.Pile?.Type}");
    }

    private static async Task DreamweaverTest()
    {
        await Bench.Play(await Bench.Give<Dreamweaver>(PileType.Hand));
        CardModel sheep = await Bench.Give<Sheep>(DreamPile.Dream);
        CardModel strike = await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Play(await Bench.Give<DreamEating>(PileType.Hand));
        Report.Check("Dreamweaver: Devoured cards go to the discard pile", new[] { sheep, strike }.All(c => c.Pile?.Type == PileType.Discard),
            $"sheep in {sheep.Pile?.Type}, strike in {strike.Pile?.Type}");
        Report.Equal("Dreamweaver: the sheep still gives its Block", 4, Bench.Doremy.Block);
    }

    private static async Task ReworkedCards()
    {
        await Terror(Foe, 6);
        await Doze(Foe);
        await Bench.Play(await Bench.Give<WakeUpCall>(PileType.Hand), Foe);
        Report.Equal("Wake-Up Call: Night Terror twice (6 + 6)", 12, Bench.Lost(Foe));
        Report.Check("Wake-Up Call wakes", !Dozing(Foe));
        Report.Equal("Wake-Up Call: Terror halved once", 3, Foe.GetPowerAmount<NightTerrorPower>());

        await Bench.Clear();
        await Bench.Play(await Bench.Give<CreepingBullet>(PileType.Hand));
        int drowsy = Bench.Enemies.Sum(e => e.GetPowerAmount<DrowsyPower>());
        Report.Equal("Creeping Bullet: 1 Drowsy per hit", 3, drowsy);

        await Bench.Clear();
        await Bench.Play(await Bench.Give<GoldenFleece>(PileType.Hand));
        await Bench.Give<Sheep>(DreamPile.Dream);
        await Bench.Play(await Bench.Give<Shearing>(PileType.Hand));
        Report.Equal("Golden Fleece: a Devoured sheep hits every enemy", 4, Bench.Lost(Other));
    }

    private static async Task DreamFormTest()
    {
        await FillDraw();
        await Bench.Play(await Bench.Give<DreamForm>(PileType.Hand));
        for (int i = 0; i < 4; i++)
        {
            await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        }
        await Bench.EndTurn();
        Report.Equal("Dream Form: 2 awaken", 2, DreamCmd.Count(Bench.Me));
    }

    private static async Task LucidDreamTest()
    {
        await Bench.Play(await Bench.Give<LucidDream>(PileType.Hand));
        CardModel card = await Bench.Give<NightmareUnleashed>(DreamPile.Dream);
        await DreamCmd.Awaken(Bench.Ctx, card);
        Report.Equal("Lucid Dream: awakened 3-cost costs 0", 0, Cost(card));
    }

    private static async Task AwakenEffects()
    {
        CardModel falling = await Bench.Give<FallingDream>(DreamPile.Dream);
        CardModel recurring = await Bench.Give<RecurringDream>(DreamPile.Dream);
        await Bench.Give<BlackSheep>(DreamPile.Dream);
        await DreamCmd.AwakenNext(Bench.Ctx, Bench.Me, 3);
        Report.Equal("Falling Dream free on awaken", 0, Cost(falling));
        Report.Equal("Black Sheep adds 2 sheep to hand", 2, PileType.Hand.GetPile(Bench.Me).Cards.Count(c => c is Sheep));
        await Bench.Play(recurring);
        Report.Equal("Recurring Dream deals 9 + 4", 13, Bench.Lost(Foe));
        Report.Check("Recurring Dream returns to the Dreamscape", recurring.Pile?.Type == DreamPile.Dream);
        await DreamCmd.Awaken(Bench.Ctx, recurring);
        await Bench.Play(recurring);
        Report.Equal("Recurring Dream then deals 17", 30, Bench.Lost(Foe));
    }

    private static async Task DreamSelfTest()
    {
        await Bench.Play(await Bench.Give<DreamSelf>(PileType.Hand));
        await Bench.Play(await Bench.Give<StrikeDoremi>(PileType.Hand));
        Report.Equal("not awakened: played once", 6, Bench.Lost(Foe));
        CardModel a = await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        CardModel b = await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await DreamCmd.AwakenNext(Bench.Ctx, Bench.Me, 2);
        await Bench.Play(a);
        Report.Equal("first awakened card played twice", 18, Bench.Lost(Foe));
        await Bench.Play(b);
        Report.Equal("second awakened card played once", 24, Bench.Lost(Foe));
        await FillDraw();
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.EndTurn();
        int before = Foe.CurrentHp + Foe.Block;
        await Bench.Play(PileType.Hand.GetPile(Bench.Me).Cards.First(c => c is StrikeDoremi));
        Report.Equal("resets next turn", 12, before - Foe.CurrentHp - Foe.Block);
    }

    private static async Task ReverieTest()
    {
        await FillDraw();
        await Bench.Play(await Bench.Give<Reverie>(PileType.Hand));
        CardModel kept = await Bench.Give<RamCharge>(PileType.Hand);
        CardModel lost = await Bench.Give<StrikeDoremi>(PileType.Hand);
        await Bench.EndTurn();
        Report.Check("Reverie dreams 1 card, which awakens next turn", InHand(kept) && Cost(kept) == 1, $"in {kept.Pile?.Type}, cost {Cost(kept)}");
        Report.Check("the rest is discarded", lost.Pile?.Type == PileType.Discard, $"in {lost.Pile?.Type}");
    }

    private static async Task DreamWorldTest()
    {
        await FillDraw();
        CardModel power = await Bench.Give<DreamWorld>(PileType.Hand);
        await Bench.Play(power);
        Report.Check("the Power itself leaves play", power.Pile == null, $"in {power.Pile?.Type}");
        CardModel[] cards = [await Bench.Give<StrikeDoremi>(PileType.Hand), await Bench.Give<DefendDoremi>(PileType.Hand), await Bench.Give<StrikeDoremi>(PileType.Hand), await Bench.Give<DefendDoremi>(PileType.Hand)];
        foreach (CardModel card in cards)
        {
            await Bench.Play(card);
        }
        Report.Check("played cards go to the Dreamscape in order", DreamCmd.Cards(Bench.Me).SequenceEqual(cards));
        CardModel woken = cards[0];
        await DreamCmd.Awaken(Bench.Ctx, woken);
        await Bench.Play(woken);
        Report.Check("a card that awakened this turn goes to the discard pile", woken.Pile?.Type == PileType.Discard, $"in {woken.Pile?.Type}");
        CardModel sheep = await Bench.Give<Sheep>(PileType.Hand);
        await Bench.Play(sheep);
        Report.Check("Exhaust cards still exhaust", sheep.Pile?.Type == PileType.Exhaust);
        await Bench.EndTurn();
        Report.Equal("1 + 2 awaken", 0, DreamCmd.Count(Bench.Me));
    }

    private static async Task ChangedCards()
    {
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Play(await Bench.Give<MidnightSnack>(PileType.Hand));
        Report.Equal("Midnight Snack 6 + 2x3", 12, Bench.Doremy.Block);
        await Bench.Clear();
        await Bench.Play(await Bench.Give<FluffyWool>(PileType.Hand));
        await Bench.Play(await Bench.Give<Sheep>(PileType.Hand));
        Report.Equal("Fluffy Wool: sheep gives 6 Block", 6, Bench.Doremy.Block);
        Report.Equal("Fluffy Wool: sheep applies 2 Drowsy", 2, Bench.Enemies.Sum(Bench.Amount<DrowsyPower>));
        await Bench.Clear();
        await Bench.Play(await Bench.Give<InsomniaCure>(PileType.Hand));
        Report.Check("Insomnia Cure: 12 Drowsy, all doze with 2 left", Bench.Enemies.All(e => Dozing(e) && Bench.Amount<DrowsyPower>(e) == 2));
        await Bench.Play(await Bench.Give<Hibernate>(PileType.Hand));
        Report.Equal("Hibernate 16 Block", 16, Bench.Doremy.Block);
        await Bench.Clear();
        CardModel eating = await Bench.Give<DreamEating>(PileType.Hand);
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        await Bench.Play(eating);
        Report.Equal("Dream Eating 2x8", 16, Bench.Lost(Foe));
        Report.Check("Dream Eating exhausts", eating.Pile?.Type == PileType.Exhaust);
        Report.Equal("Dream Self costs 2", 2, Cost(await Bench.Give<DreamSelf>(PileType.Hand)));
        Report.Equal("Eternal Sleep costs 2", 2, Cost(await Bench.Give<EternalSleep>(PileType.Hand)));
        await Bench.Clear();
        await Bench.Play(await Bench.Give<HundredSheep>(PileType.Hand, upgraded: true));
        Report.Check("Hundred Sheep+ creates Sheep+", DreamCmd.Cards(Bench.Me).Any() && DreamCmd.Cards(Bench.Me).All(c => c is Sheep && c.IsUpgraded));
        await Bench.Clear();
        for (int i = 0; i < 4; i++)
        {
            await Bench.Give<StrikeDoremi>(PileType.Discard);
        }
        await Bench.Play(await Bench.Give<DreamJournal>(PileType.Hand, upgraded: true));
        Report.Equal("Dream Journal+ takes 3", 3, DreamCmd.Count(Bench.Me));
        await Bench.Clear();
        HashSet<CardModel> offered = [];
        for (int i = 0; i < 25; i++)
        {
            await Bench.Clear();
            Bench.Selector.Next = (options, _, _) => { offered.UnionWith(options.Select(o => o.CanonicalInstance)); return options.Take(1); };
            await Bench.Play(await Bench.Give<WishfulThinking>(PileType.Hand));
            CardModel chosen = DreamCmd.Cards(Bench.Me).Single();
            if (Cost(chosen) != 0 || !chosen.IsUpgraded)
            {
                Report.Check("Wishful Thinking card is upgraded and free", false, $"{chosen.Id} cost {Cost(chosen)}");
            }
        }
        Report.Check("Wishful Thinking never offers X cost", offered.Count > 0 && !offered.Any(c => c.EnergyCost.CostsX), $"{offered.Count} different cards offered");
    }

    private static async Task DeepDreamerTest()
    {
        await FillDraw();
        await Bench.Power<DeepDreamerPower>(Bench.Doremy, 2);
        for (int i = 0; i < 20; i++)
        {
            await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        }
        await Bench.EndTurn();
        Report.Equal("Deep Dreamer: 40 Block absorbs the enemy turn", 0, Bench.Lost(Bench.Doremy));
    }

    private static async Task TurnPowers()
    {
        await FillDraw();
        await Bench.Power<SheepDogPower>(Bench.Doremy, 1);
        await Bench.Power<SweetSlumberPower>(Bench.Doremy, 2);
        await Bench.Power<HauntedNightsPower>(Bench.Doremy, 5);
        await Bench.EndTurn();
        Report.Equal("Sheep Dog: 1 sheep in hand", 1, PileType.Hand.GetPile(Bench.Me).Cards.Count(c => c is Sheep));
        Report.Equal("Sweet Slumber: 2 Drowsy", 2, Bench.Amount<DrowsyPower>(Other));
        Report.Equal("Haunted Nights: 5 Night Terror", 5, Bench.Amount<NightTerrorPower>(Other));
    }

    private static async Task CombatEnd()
    {
        await Bench.Give<StrikeDoremi>(DreamPile.Dream);
        int deck = Bench.Me.Deck.Cards.Count;
        await Bench.Fight();
        Report.Equal("new combat: only the relic's 3 sheep", 3, DreamCmd.Count(Bench.Me));
        Report.Equal("deck untouched", deck, Bench.Me.Deck.Cards.Count);
    }

    private static async Task AncientRelics()
    {
        ArchaicTooth tooth = (ArchaicTooth)ModelDb.Relic<ArchaicTooth>().ToMutable();
        Report.Check("Archaic Tooth accepts Doremy", tooth.SetupForPlayer(Bench.Me));
        Report.Check("Archaic Tooth offers Baku Feast", tooth.AncientCard?.Id == ModelDb.Card<BakuFeast>().Id, $"{tooth.AncientCard?.Id}");
        await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(tooth, Bench.Me);
        Report.Check("Baku Bite became Baku Feast", Bench.Me.Deck.Cards.Any(c => c is BakuFeast) && !Bench.Me.Deck.Cards.Any(c => c is BakuBite));
        DustyTome tome = (DustyTome)ModelDb.Relic<DustyTome>().ToMutable();
        tome.SetupForPlayer(Bench.Me);
        Report.Check("Dusty Tome offers Dream World", tome.AncientCard == ModelDb.Card<DreamWorld>().Id, $"{tome.AncientCard}");
        await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(tome, Bench.Me);
        Report.Check("Dream World added, upgraded", Bench.Me.Deck.Cards.Any(c => c is DreamWorld && c.IsUpgraded));
    }
}
