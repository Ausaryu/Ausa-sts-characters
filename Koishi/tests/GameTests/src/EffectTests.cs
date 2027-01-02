using HarmonyLib;
using MegaCrit.Sts2.Core.Combat.History;

namespace KoishiTest;

/// <summary>L'effet chiffré de chaque carte commune, de base et améliorée. Les Inconscientes se jouent par une vraie fin de tour.</summary>
public static partial class EffectTests
{
    private sealed record Effect(int Damage = 0, int Block = 0, int Other = 0, int Weak = 0, int Vulnerable = 0, int OtherWeak = 0, int OtherVulnerable = 0)
    {
        public static Effect operator -(Effect a, Effect b) => new(a.Damage - b.Damage, a.Block - b.Block, a.Other - b.Other,
            a.Weak - b.Weak, a.Vulnerable - b.Vulnerable, a.OtherWeak - b.OtherWeak, a.OtherVulnerable - b.OtherVulnerable);
    }

    /// <summary>L'état du combat après chaque carte jouée, rejeux compris, avant le tour des ennemis.</summary>
    private static readonly List<(CardModel Card, Effect Total)> s_plays = [];

    private static Creature s_target = null!, s_other = null!;

    public static async Task Run()
    {
        await Bench.StartRun();
        await Bench.Fight();
        Report.TakeErrors();
        await Unconscious();
        await Conscious();
    }

    private static async Task Unconscious()
    {
        // Une Pulsion à gauche se joue, avec 9 dégâts et 4 d'Armure notés avant la carte essayée.
        Func<Task> impulse = () => Bench.Give<KoishiImpulse>(PileType.Hand);
        Func<Task> strike = () => Bench.Give<StrikeKoishi>(PileType.Hand);

        await EndTurn<KoishiStrayThorn>("alone", new(7), new(9));
        await EndTurn<KoishiStrayThorn>("after a played card", new(11), new(15), left: impulse);
        await EndTurn<KoishiStrayThorn>("after a card of another kind", new(7), new(9), left: async () => { await impulse(); await strike(); });
        await EndTurn<KoishiStrayThorn>("replayed after a played card", new(22), new(30), left: impulse, replay: true);
        await EndTurn<KoishiMindElsewhere>("alone", new(Block: 6), new(Block: 8));
        await EndTurn<KoishiMindElsewhere>("after a played card", new(Block: 10), new(Block: 14), left: impulse);

        await EndTurn<KoishiPebbles>("first", new(3), new(5));
        await EndTurn<KoishiPebbles>("third", new(5), new(7), left: async () => { await impulse(); await impulse(); });
        await EndTurn<KoishiPebbles>("after a replayed card", new(4), new(6), left: async () => (await Bench.Give<KoishiImpulse>(PileType.Hand)).BaseReplayCount = 2);
        await EndTurn<KoishiSmoothPebble>("first", new(Block: 3), new(Block: 5));
        await EndTurn<KoishiSmoothPebble>("third", new(Block: 5), new(Block: 7), left: async () => { await impulse(); await impulse(); });

        await EndTurn<KoishiAbsentSwing>("", new(7, Other: 7), new(10, Other: 10));
        await EndTurn<KoishiSkippingStone>("", new(3, Other: 3), new(5, Other: 5), energy: 0);
        await EndTurn<KoishiUnknownCaller>("", new(7, Weak: 1), new(9, Weak: 2));

        await EndTurn<KoishiRightBehindYou>("rightmost", new(12), new(16), left: strike);
        await EndTurn<KoishiRightBehindYou>("replayed", new(24), new(32), replay: true);
        await EndTurn<KoishiRightBehindYou>("not rightmost", new(6), new(8), right: strike);

        await EndTurn<KoishiDriftingBlow>("no energy left", new(4), new(6), energy: 0);
        await EndTurn<KoishiDriftingBlow>("3 energy left", new(10), new(15), energy: 3);
        await EndTurn<KoishiCarefree>("no energy left", new(Block: 4), new(Block: 6), energy: 0);
        await EndTurn<KoishiCarefree>("3 energy left", new(Block: 10), new(Block: 15), energy: 3);

        await EndTurn<KoishiSoftSteps>("", new(Block: 6), new(Block: 9), hand: 6);
        await EndTurn<KoishiSoftSteps>("replayed", new(Block: 12), new(Block: 18), hand: 7, replay: true);
    }

    private static async Task Conscious()
    {
        await Play<KoishiHatToss>("Hat Toss", 1, new(8), new(11), async (card, up) =>
        {
            (CardModel a, CardModel b, CardModel c) = await Three();
            Choose(c);
            await Played(card);
            Hand("the chosen card is at the far left", c, a, b);
        });
        await Play<KoishiHatToss>("Hat Toss alone in hand", 1, new(8), new(11), async (card, up) =>
        {
            await Played(card);
            Hand("nothing to move");
        });
        await Play<KoishiHatPulledLow>("Hat Pulled Low", 1, new(Block: 8), new(Block: 11), async (card, up) =>
        {
            (CardModel a, CardModel b, CardModel c) = await Three();
            Choose(a);
            await Played(card);
            Hand("the chosen card is at the far right", b, c, a);
        });
        await Play<KoishiOnAWhim>("On a Whim", 0, new(), new(), async (card, up) =>
        {
            (CardModel a, CardModel b, CardModel c) = await Three();
            CardModel drawn = PileType.Draw.GetPile(Bench.Me).Cards[0];
            Choose(drawn, b);
            await Played(card);
            Hand("moved", up ? [b, drawn, a, c] : [drawn, a, b, c]);
        });
        await Play<KoishiDriftingPetal>("Drifting Petal", 1, new(6), new(9), async (card, up) =>
        {
            CardModel found = await Bench.Give<KoishiImpulse>(PileType.Draw);
            await Bench.Give<KoishiImpulse>(PileType.Discard);
            await Played(card);
            Hand("the Unconscious card of the draw pile", found);
        });
        await Play<KoishiDriftingPetal>("Drifting Petal, none in the draw pile", 1, new(6), new(9), async (card, up) =>
        {
            await Bench.Give<KoishiImpulse>(PileType.Discard);
            await Played(card);
            Hand("nothing, and no shuffle");
            Report.Equal("discard pile", 2, Bench.Pile(PileType.Discard));
        });
        await Play<KoishiIdleGesture>("Idle Gesture", 0, new(4), new(7), async (card, up) =>
        {
            CardModel kept = await Bench.Give<DefendKoishi>(PileType.Hand);
            CardModel drawn = PileType.Draw.GetPile(Bench.Me).Cards[0];
            Choose(drawn);
            await Played(card);
            Hand("one drawn, one discarded", kept);
            Report.Equal("the drawn card", PileType.Discard, drawn.Pile?.Type);
        });
        await Play<KoishiStroll>("Stroll", 1, new(Block: 5), new(Block: 8), async (card, up) =>
        {
            CardModel left = await Bench.Give<DefendKoishi>(PileType.Hand);
            List<CardModel> drawn = PileType.Draw.GetPile(Bench.Me).Cards.Take(2).ToList();
            Choose(left);
            await Played(card);
            Hand("two drawn, one discarded", [.. drawn]);
        });
        await Play<KoishiBrambleLash>("Bramble Lash", 1, new(9), new(12), async (card, up) =>
        {
            await Bench.Give<KoishiImpulse>(PileType.Hand);
            await Bench.Give<StrikeKoishi>(PileType.Hand);
            await Bench.Give<KoishiPebbles>(PileType.Hand);
            await Played(card);
        });
        await Play<KoishiBrambleLash>("Bramble Lash, no Unconscious card", 1, new(5), new(6), async (card, up) => await Played(card));
        await Play<KoishiThreeTwirls>("Three Little Twirls", 1, new(), new(), async (card, up) =>
        {
            (CardModel a, CardModel b, CardModel c) = await Three();
            List<CardModel> drawn = PileType.Draw.GetPile(Bench.Me).Cards.Take(up ? 4 : 3).ToList();
            ChooseInTurn([a, b]);
            await Played(card);
            Hand("two discarded, then the draw", [c, .. drawn]);
        });
        await Play<KoishiThreeTwirls>("Three Little Twirls, one card in hand", 1, new(), new(), async (card, up) =>
        {
            await Bench.Give<DefendKoishi>(PileType.Hand);
            await Played(card);
            Report.Equal("drawn anyway", up ? 4 : 3, Bench.Pile(PileType.Hand));
            Report.Equal("discarded", 2, Bench.Pile(PileType.Discard));
        });
        await Play<KoishiClearOut>("Clear Out", 0, new(), new(), async (card, up) =>
        {
            (CardModel a, CardModel b, CardModel c) = await Three();
            CardModel impulse = await Bench.Give<KoishiImpulse>(PileType.Hand);
            List<CardModel> drawn = PileType.Draw.GetPile(Bench.Me).Cards.Take(3).ToList();
            Bench.Selector.Next = (options, min, max) =>
            {
                Report.Equal("from none to all of them", (0, up ? 3 : 2), (min, max));
                Report.Check("no Unconscious card offered", options.SequenceEqual([a, b, c]));
                return options.Take(max);
            };
            await Played(card);
            Hand("as many drawn", up ? [impulse, .. drawn] : [c, impulse, drawn[0], drawn[1]]);
        });
        await Play<KoishiClearOut>("Clear Out, nothing chosen", 0, new(), new(), async (card, up) =>
        {
            CardModel kept = await Bench.Give<DefendKoishi>(PileType.Hand);
            Bench.Selector.Next = (_, _, _) => [];
            await Played(card);
            Hand("nothing drawn", kept);
        });
    }

    /// <summary>Donne la carte entre celles de gauche et de droite, termine le tour, et compare ce qu'elle a fait, rejeux additionnés.</summary>
    private static async Task EndTurn<T>(string when, Effect normal, Effect upgraded, Func<Task>? left = null, Func<Task>? right = null, int energy = 5, int hand = 5, bool replay = false, Action<CardModel>? after = null)
        where T : UnconsciousCard
    {
        foreach (bool up in new[] { false, true })
        {
            await Test($"{typeof(T).Name}{(up ? "+" : "")} {when}", async () =>
            {
                await Ready(energy);
                await (left?.Invoke() ?? Task.CompletedTask);
                CardModel card = await Bench.Give<T>(PileType.Hand, up);
                card.BaseReplayCount = replay ? 1 : 0;
                await (right?.Invoke() ?? Task.CompletedTask);
                await Bench.EndTurn();
                int first = s_plays.FindIndex(play => play.Card == card), last = s_plays.FindLastIndex(play => play.Card == card);
                if (Report.Equal("plays", replay ? 2 : 1, first < 0 ? 0 : last - first + 1))
                {
                    Report.Equal("effect", up ? upgraded : normal, s_plays[last].Total - (first > 0 ? s_plays[first - 1].Total : new()));
                }

                Report.Equal("next hand", hand, Bench.Pile(PileType.Hand));
                after?.Invoke(card);
            });
        }
    }

    private static async Task Play<T>(string name, int cost, Effect normal, Effect upgraded, Func<CardModel, bool, Task> body)
        where T : KoishiCard
    {
        foreach (bool up in new[] { false, true })
        {
            await Test(name + (up ? "+" : ""), async () =>
            {
                await Ready(5);
                CardModel card = await Bench.Give<T>(PileType.Hand, up);
                await body(card, up);
                Report.Equal("effect", up ? upgraded : normal, Now());
                Report.Equal("energy left", 5 - cost, Bench.Me.PlayerCombatState!.Energy);
            });
        }
    }

    private static async Task Ready(int energy)
    {
        await Bench.Clear(energy);
        for (int i = 0; i < 12; i++)
        {
            await Bench.Give<StrikeKoishi>(PileType.Draw);
        }

        s_target = Instinct.Target(Bench.Me)!;
        s_other = Bench.Enemies.Single(enemy => enemy != s_target);
        s_plays.Clear();
    }

    private static async Task<(CardModel, CardModel, CardModel)> Three() =>
        (await Bench.Give<StrikeKoishi>(PileType.Hand), await Bench.Give<DefendKoishi>(PileType.Hand), await Bench.Give<KoishiWandering>(PileType.Hand));

    /// <summary>Une carte par choix, dans cet ordre.</summary>
    private static void Choose(params CardModel[] cards) => ChooseInTurn(cards.Select(card => new[] { card }).ToArray());

    private static void ChooseInTurn(params CardModel[][] choices)
    {
        Queue<CardModel[]> queue = new(choices);
        Bench.Selector.Next = (options, _, _) =>
        {
            CardModel[] chosen = queue.Dequeue();
            Report.Check("offered by the choice", chosen.All(options.Contains));
            return chosen;
        };
    }

    private static async Task Played(CardModel card) =>
        Report.Check("played", await Bench.Play(card, card.TargetType == TargetType.AnyEnemy ? s_target : null));

    private static void Hand(string what, params CardModel[] expected)
    {
        IReadOnlyList<CardModel> hand = PileType.Hand.GetPile(Bench.Me).Cards;
        Report.Check(what, hand.SequenceEqual(expected), string.Join(", ", hand.Select(card => card.Id.Entry)));
    }

    private static Effect Now() => new(Bench.Lost(s_target), Bench.Hero.Block, Bench.Lost(s_other), Bench.Amount<WeakPower>(s_target),
        Bench.Amount<VulnerablePower>(s_target), Bench.Amount<WeakPower>(s_other), Bench.Amount<VulnerablePower>(s_other));

    private static async Task Test(string name, Func<Task> body)
    {
        Report.Info(name);
        try
        {
            if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
            {
                await Bench.Fight();
            }

            await body().WaitAsync(TimeSpan.FromSeconds(40));
        }
        catch (Exception e)
        {
            Report.Check(name, false, "exception " + e);
        }

        List<string> errors = Report.TakeErrors();
        Report.Check($"{name}: no error logged", errors.Count == 0, string.Join(" || ", errors));
    }

    [HarmonyPatch(typeof(CombatHistory), nameof(CombatHistory.CardPlayFinished))]
    private static class NoteEffect
    {
        private static void Postfix(CardPlay cardPlay)
        {
            if (s_target is not null)
            {
                s_plays.Add((cardPlay.Card, Now()));
            }
        }
    }
}
