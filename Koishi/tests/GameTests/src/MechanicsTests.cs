using HarmonyLib;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KoishiTest;

/// <summary>L'Instinct et la séquence de fin de tour, dans de vrais combats.</summary>
public static class MechanicsTests
{
    /// <summary>Cartes jouées, dans l'ordre, notées hors de l'historique que le jeu vide à la fin du combat.</summary>
    private static readonly List<CardPlay> s_plays = [];

    /// <summary>Ce que fait la prochaine Pulsion en plus de son effet : aucune carte du coeur ne change la main pendant la séquence.</summary>
    private static Func<Task>? s_during;

    private static Creature Left => Bench.Enemies.MinBy(X)!;
    private static Creature Right => Bench.Enemies.MaxBy(X)!;

    public static async Task Run()
    {
        await Bench.StartRun();
        await Bench.Fight();
        await Sequence();
        await Targets();
        await Ends();
    }

    private static async Task Sequence()
    {
        await Test("Instinct is 1 plus the unspent energy", async () =>
        {
            foreach ((int energy, int played) in new[] { (0, 1), (1, 2), (3, 4) })
            {
                await Bench.Clear(energy);
                await Deck();
                for (int i = 0; i < 6; i++)
                {
                    await Bench.Give<KoishiImpulse>(PileType.Hand);
                }
                Report.Equal($"{energy} energy: expected Instinct", energy + 1, Instinct.Expected(Bench.Me));
                await EndTurn();
                Report.Equal($"{energy} energy: Impulses played", played, s_plays.Count);
            }
        });
        await Test("spent energy gives no Instinct", async () =>
        {
            await Bench.Clear(2);
            await Deck();
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Play(await Bench.Give<DefendKoishi>(PileType.Hand));
            await Bench.Play(await Bench.Give<DefendKoishi>(PileType.Hand));
            await EndTurn();
            Report.Equal("only the free one", 1, s_plays.Count);
        });
        await Test("unspent Instinct is lost", async () =>
        {
            await Bench.Clear(5);
            await Deck();
            await EndTurn();
            await Bench.Clear(0);
            await Deck();
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await EndTurn();
            Report.Equal("nothing kept from the turn before", 1, s_plays.Count);
        });
        await Test("left to right, before the hand is discarded", async () =>
        {
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel strike = await Bench.Give<StrikeKoishi>(PileType.Hand);
            CardModel second = await Bench.Give<KoishiImpulse>(PileType.Hand, upgraded: true);
            CardModel third = await Bench.Give<KoishiImpulse>(PileType.Hand);
            PileType? strikeDuring = null;
            s_during = () =>
            {
                strikeDuring = strike.Pile?.Type;
                return Task.CompletedTask;
            };
            await EndTurn();
            Order("order", first, second, third);
            Report.Equal("the Strike is still in hand meanwhile", PileType.Hand, strikeDuring);
            Report.Equal("damage 7 + 9 + 7", 23, Bench.Lost(Left));
        });
        await Test("only the first Impulse of the turn gives Block", async () =>
        {
            await Bench.Give<KoishiImpulse>(PileType.Hand, upgraded: true);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await EndTurn();
            Report.Equal("Block after each", "6, 6", string.Join(", ", s_blocks));
            await Bench.Clear();
            await Deck();
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await EndTurn();
            Report.Equal("again on the next turn", "4", string.Join(", ", s_blocks));
        });
        await Test("a card that costs too much is skipped", async () =>
        {
            await Bench.Clear(1);
            await Deck();
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel costly = await Bench.Give<KoishiImpulse>(PileType.Hand, upgraded: true);
            CardModel last = await Bench.Give<KoishiImpulse>(PileType.Hand);
            s_costly = costly;
            Report.Check("planned without it", Instinct.Planned(Bench.Me).SequenceEqual([first, last]));
            await EndTurn();
            Order("the next affordable one is played", first, last);
        });
        await Test("the hand changes during the sequence", async () =>
        {
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel leaving = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel last = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel? coming = null;
            s_during = async () =>
            {
                await CardCmd.Discard(Bench.Ctx, leaving);
                coming = await Bench.Give<KoishiImpulse>(PileType.Hand);
            };
            await EndTurn();
            Order("one gone, one added", first, last, coming!);
        });
        await Test("each card is tried once", async () =>
        {
            await Bench.Clear(5);
            await Deck();
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel costly = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel second = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel third = await Bench.Give<KoishiImpulse>(PileType.Hand);
            s_costly = costly;
            s_cost = 9;
            s_during = () =>
            {
                s_during = async () =>
                {
                    s_costly = null;
                    await CardPileCmd.Add(first, PileType.Hand);
                };
                return Task.CompletedTask;
            };
            await EndTurn();
            Order("neither the one drawn again nor the one skipped", first, second, third);
            Report.Check("order of the hand kept", Instinct.LastSequence(Bench.Me)!.Order.SequenceEqual([first, costly, second, third]));
        });
        await Test("the energy turned into Instinct is spent", async () =>
        {
            RelicModel iceCream = await RelicCmd.Obtain(ModelDb.Relic<IceCream>().ToMutable(), Bench.Me);
            await Bench.Clear(2);
            await Deck();
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await EndTurn();
            Report.Equal("Ice Cream keeps none of it", Bench.Me.PlayerCombatState!.MaxEnergy, Bench.Me.PlayerCombatState.Energy);
            Report.Equal("unspent energy still known", 2, Instinct.LastSequence(Bench.Me)!.UnspentEnergy);
            await RelicCmd.Remove(iceCream);
        });
        await Test("a replay is the first card again", async () =>
        {
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand);
            first.BaseReplayCount = 1;
            CardModel second = await Bench.Give<KoishiImpulse>(PileType.Hand);
            second.BaseReplayCount = 1;
            await EndTurn();
            Order("each replayed", first, first, second, second);
            Report.Equal("Block after each", "4, 8, 8, 8", string.Join(", ", s_blocks));
        });
        await Test("Ethereal and Retain", async () =>
        {
            await Bench.Clear(1);
            await Deck();
            CardModel ethereal = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel retained = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel etherealLeft = await Bench.Give<KoishiImpulse>(PileType.Hand);
            CardModel retainedLeft = await Bench.Give<KoishiImpulse>(PileType.Hand);
            ethereal.AddKeyword(CardKeyword.Ethereal);
            etherealLeft.AddKeyword(CardKeyword.Ethereal);
            retained.AddKeyword(CardKeyword.Retain);
            retainedLeft.AddKeyword(CardKeyword.Retain);
            await EndTurn();
            Order("played like the others", ethereal, retained);
            Report.Equal("played ones are discarded", (PileType.Discard, PileType.Discard), (ethereal.Pile?.Type, retained.Pile?.Type));
            Report.Equal("unplayed Ethereal is exhausted", PileType.Exhaust, etherealLeft.Pile?.Type);
            Report.Equal("unplayed Retain stays in hand", PileType.Hand, retainedLeft.Pile?.Type);
            await EndTurn();
            Order("and plays on the next turn", retainedLeft);
        });
        await Test("no manual play", async () =>
        {
            CardModel card = await Bench.Give<KoishiImpulse>(PileType.Hand);
            Report.Check("keyword", card.Keywords.Contains(Instinct.Unconscious) && !card.Keywords.Contains(CardKeyword.Unplayable));
            Report.Check("refused", !card.CanPlay() && !await Bench.Play(card));
            await Bench.Settle();
            Report.Equal("still in hand, nothing paid", (PileType.Hand, 10, 0), (card.Pile?.Type, Bench.Me.PlayerCombatState!.Energy, Bench.Lost(Left)));
        });
    }

    private static async Task Targets()
    {
        await Bench.Fight();
        await Test("no target chosen: the leftmost on screen", async () =>
        {
            await Hit("leftmost", Left);
            // L'ordre des ennemis dans le combat ne compte pas : les deux échangent leur place à l'écran.
            NCreature a = Left.GetCreatureNode()!, b = Right.GetCreatureNode()!;
            (a.GlobalPosition, b.GlobalPosition) = (b.GlobalPosition, a.GlobalPosition);
            await Hit("leftmost once swapped", Left);
            (a.GlobalPosition, b.GlobalPosition) = (b.GlobalPosition, a.GlobalPosition);
        });
        await Test("the enemy aimed at with an Attack, kept on later turns", async () =>
        {
            Creature right = Right;
            await Bench.Play(await Bench.Give<StrikeKoishi>(PileType.Hand), right);
            await Bench.Play(await Bench.Give<DefendKoishi>(PileType.Hand));
            await Hit("aimed", right);
            await Hit("next turn", right);
            await CardCmd.AutoPlay(Bench.Ctx, await Bench.Give<StrikeKoishi>(PileType.Hand), Left);
            await Hit("a card played by itself changes nothing", right);
            await Bench.Play(await Bench.Give<StrikeKoishi>(PileType.Hand), Left);
            await Hit("aimed elsewhere", Left);
        });
        await Test("the target dies during the turn", async () =>
        {
            Creature left = Left, right = Right;
            await Bench.Play(await Bench.Give<StrikeKoishi>(PileType.Hand), right);
            await CreatureCmd.Kill(right);
            await Bench.Settle();
            await Hit("back to the leftmost", left);
        });
        await Test("the target dies during the sequence", async () =>
        {
            Creature left = Left, right = Right;
            await Bench.Play(await Bench.Give<StrikeKoishi>(PileType.Hand), right);
            await CreatureCmd.SetCurrentHp(right, 5);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await EndTurn();
            Report.Check("one on the target, one on the leftmost left", s_plays.Select(p => p.Target).SequenceEqual([right, left]));
            await Hit("and on later turns", left);
        });
    }

    private static async Task Ends()
    {
        await Test("the last enemy dies during the sequence", async () =>
        {
            foreach (Creature enemy in Bench.Enemies)
            {
                await CreatureCmd.SetCurrentHp(enemy, 1);
            }
            CardModel first = await Bench.Give<KoishiImpulse>(PileType.Hand), second = await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            s_plays.Clear();
            PlayerCmd.EndTurn(Bench.Me, canBackOut: false);
            await Bench.WaitUntil(() => !CombatManager.Instance.IsInProgress, 20, "combat end");
            await Task.Delay(300);
            Order("the sequence stops there", first, second);
            Report.Check("combat won", Bench.Hero.IsAlive);
        });
    }

    private static float X(Creature creature) => creature.GetCreatureNode()!.GlobalPosition.X;

    /// <summary>De quoi piocher au tour suivant sans remélanger la défausse.</summary>
    private static async Task Deck()
    {
        for (int i = 0; i < 12; i++)
        {
            await Bench.Give<StrikeKoishi>(PileType.Draw);
        }
    }

    private static Task EndTurn()
    {
        s_plays.Clear();
        s_blocks.Clear();
        return Bench.EndTurn();
    }

    private static async Task Hit(string what, Creature expected)
    {
        await Deck();
        await Bench.Give<KoishiImpulse>(PileType.Hand);
        await EndTurn();
        Report.Check(what, s_plays.Count == 1 && s_plays[0].Target == expected, $"{s_plays.Count} plays, target at {(s_plays.FirstOrDefault()?.Target is { IsAlive: true } t ? X(t) : null)}");
    }

    private static void Order(string what, params CardModel[] expected) =>
        Report.Check(what, s_plays.Select(p => p.Card).SequenceEqual(expected), $"{s_plays.Count} plays, {expected.Length} expected");

    private static async Task Test(string name, Func<Task> body)
    {
        try
        {
            s_during = null;
            s_costly = null;
            s_cost = 2;
            if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
            {
                await Bench.Fight();
            }
            await Bench.Clear();
            await Deck();
            Report.TakeErrors();
            Report.Info(name);
            await body().WaitAsync(TimeSpan.FromSeconds(60));
        }
        catch (Exception e)
        {
            Report.Check(name, false, "exception " + e);
        }

        List<string> errors = Report.TakeErrors();
        Report.Check($"{name}: no error logged", errors.Count == 0, string.Join(" || ", errors));
    }

    private static readonly List<int> s_blocks = [];
    private static CardModel? s_costly;
    private static int s_cost;

    [HarmonyPatch(typeof(CombatHistory), nameof(CombatHistory.CardPlayStarted))]
    private static class NotePlay
    {
        private static void Postfix(CardPlay cardPlay) => s_plays.Add(cardPlay);
    }

    /// <summary>Les cartes du coeur coûtent toutes 1 : une seule est rendue trop chère pour le test.</summary>
    [HarmonyPatch(typeof(UnconsciousCard), nameof(UnconsciousCard.InstinctCostNow))]
    private static class Costly
    {
        private static void Postfix(UnconsciousCard __instance, ref int __result)
        {
            if (__instance == s_costly)
            {
                __result = s_cost;
            }
        }
    }

    [HarmonyPatch(typeof(KoishiImpulse), "OnPlay")]
    private static class DuringImpulse
    {
        private static void Postfix(ref Task __result) => __result = Then(__result);

        private static async Task Then(Task play)
        {
            await play;
            s_blocks.Add(Bench.Hero.Block);
            if (s_during is { } during)
            {
                s_during = null;
                await during();
            }
        }
    }
}
