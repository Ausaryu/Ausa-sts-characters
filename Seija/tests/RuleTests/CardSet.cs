using static RuleTests.Suite;

namespace RuleTests;

/// <summary>L'effet chiffré de chaque carte, de base et améliorée, sur chaque face.</summary>
internal static class CardSet
{
    private sealed record Effect(int Damage = 0, int Block = 0, int Other = 0, int Draw = 0, int Energy = 0, int Weak = 0, int Vulnerable = 0);

    /// <summary>Joue la carte après ce nombre de bascules, et compare tout ce qu'elle a fait au combat.</summary>
    private static void Card<T>(int flips, Effect normal, Effect upgraded, int cost = 1, bool flipsAfter = false, int hp = 1000)
        where T : CardModel
    {
        foreach (bool up in new[] { false, true })
        {
            Test($"card: {typeof(T).Name}{(up ? "+" : "")} after {flips} flips", async () =>
            {
                Fight f = new(2, hp: hp);
                for (int i = 0; i < 9; i++) f.Give<DefendSeija>(pile: PileType.Draw);
                for (int i = 0; i < flips; i++) await f.Flip();
                T card = f.Give<T>(up);
                Equal(Math.Max(0, cost), card.EnergyCost.GetWithModifiers(CostModifiers.All), "cost");
                int energy = f.Energy - cost;
                await f.Play(card);
                Effect actual = new(
                    f.Hurt(0, hp), f.Block, f.Hurt(1, hp), PileType.Hand.GetPile(f.Me).Cards.Count, f.Energy - energy,
                    f.Enemy.GetPowerAmount<WeakPower>(), f.Enemy.GetPowerAmount<VulnerablePower>());
                Equal(up ? upgraded : normal, actual, "effect");
                Equal(flips + (flipsAfter || card is TwoFacedCard ? 1 : 0), Sense.FlipsThisTurn(f.Me), "flips");
            });
        }
    }

    private static void Faces<T>(Effect upright, Effect uprightUp, Effect reversed, Effect reversedUp, int cost = 1)
        where T : TwoFacedCard
    {
        Card<T>(0, upright, uprightUp, cost);
        Card<T>(1, reversed, reversedUp, cost);
        Card<T>(2, upright, uprightUp, cost);
    }

    public static void Register()
    {
        Card<StrikeSeija>(0, new(6), new(9));
        Card<DefendSeija>(1, new(0, 5), new(0, 8));
        Faces<SeijaReverseNeedle>(new(6), new(8), new(10), new(13));
        Faces<SeijaElusiveCloth>(new(0, 5), new(0, 7), new(0, 9), new(0, 12));
        Faces<SeijaMirrorDanmaku>(new(5, Other: 5), new(7, Other: 7), new(9, Other: 9), new(12, Other: 12));
        Card<SeijaInvertedKick>(0, new(8), new(11));
        Card<SeijaInvertedKick>(1, new(8, Draw: 1), new(11, Draw: 1));
        Card<SeijaFallUpward>(0, new(14), new(19), 2, true);
        Faces<SeijaStuckOutTongue>(new(3, Weak: 1), new(6, Weak: 1), new(3, Vulnerable: 1), new(6, Vulnerable: 1), 0);
        Card<SeijaDoubleTalk>(0, new(10), new(14));
        Faces<SeijaReverseHierarchy>(new(0, 4, Draw: 1), new(0, 7, Draw: 1), new(0, 11), new(0, 14));
        Card<SeijaRiftUmbrella>(0, new(0, 4), new(0, 7), 0, true);
        Card<SeijaRiftUmbrella>(1, new(0, 4), new(0, 7), 0);
        Card<SeijaChangeOfHeart>(1, new(0, 7), new(0, 10), 1, true);
        Card<SeijaOutlawHideout>(0, new(0, 6), new(0, 9));
        Card<SeijaOutlawHideout>(2, new(0, 11), new(0, 14));
        Card<SeijaMockBow>(0, new(0, 6, Weak: 1), new(0, 9, Weak: 1));
        Faces<SeijaEvilInTheMirror>(new(20), new(26), new(10, 12), new(13, 15), 2);
        Card<SeijaNeedleRain>(0, new(5), new(7));
        Card<SeijaNeedleRain>(3, new(20), new(28));
        Card<SeijaOverturnEverything>(0, new(16, Other: 16), new(22, Other: 22), 3);
        Card<SeijaOverturnEverything>(2, new(16, Other: 16), new(22, Other: 22), 1);
        Faces<SeijaInvertedWorld>(new(Draw: 2), new(Draw: 3), new(Energy: 2), new(Energy: 2));
        Card<SeijaWrongWayLabel>(0, new(Draw: 1), new(Draw: 2), 0);
        Card<SeijaFeignedObedience>(0, new(0, 13, Draw: 2), new(0, 17, Draw: 2), 2);
        Card<SeijaFeignedObedience>(1, new(0, 13), new(0, 17), 2);
        Faces<SeijaDreamBow>(new(26), new(34), new(13, Draw: 3), new(18, Draw: 3), 2);
        Card<SeijaGekokujo>(0, new(26), new(34), 2);
        Card<SeijaGekokujo>(0, new(13), new(17), 2, hp: 72);
        Card<SeijaInvertedCastle>(0, new(0, 14), new(0, 18), 2);
        Card<SeijaInvertedCastle>(3, new(0, 29), new(0, 36), 2);
        Faces<SeijaTrueReverseNeedle>(new(14), new(18), new(22), new(28));

        Test("card: Overturn Everything never costs less than 0", async () =>
        {
            Fight f = new();
            for (int i = 0; i < 5; i++) await f.Flip();
            Equal(0, f.Give<SeijaOverturnEverything>().EnergyCost.GetWithModifiers(CostModifiers.All), "cost");
        });
        Test("card: Swap Ranks", async () =>
        {
            Fight f = new();
            CardModel strike = f.Give<StrikeSeija>(), bow = f.Give<SeijaDreamBow>();
            await f.Play<SeijaSwapRanks>();
            Equal((2, 1), (strike.EnergyCost.GetWithModifiers(CostModifiers.All), bow.EnergyCost.GetWithModifiers(CostModifiers.All)), "costs");
            await f.EndTurn();
            Equal((1, 2), (strike.EnergyCost.GetWithModifiers(CostModifiers.All), bow.EnergyCost.GetWithModifiers(CostModifiers.All)), "costs after the turn");
        });
        Test("card: Swap Ranks counts a discount of the card once", async () =>
        {
            Fight f = new();
            await f.Flip();
            CardModel all = f.Give<SeijaOverturnEverything>(), strike = f.Give<StrikeSeija>();
            await f.Play<SeijaSwapRanks>();
            Equal((0, 3), (all.EnergyCost.GetWithModifiers(CostModifiers.All), strike.EnergyCost.GetWithModifiers(CostModifiers.All)), "costs");
        });
        Test("card: Swap Ranks with one other card", async () =>
        {
            Fight f = new();
            CardModel strike = f.Give<StrikeSeija>();
            SeijaSwapRanks swap = await f.Play<SeijaSwapRanks>();
            Equal((1, PileType.Exhaust), (strike.EnergyCost.GetWithModifiers(CostModifiers.All), swap.Pile!.Type), "cost and pile");
        });
        Test("card: upgraded powers and keywords", () =>
        {
            Fight f = new();
            Equal(4, f.Give<SeijaAmanojaku>(true).DynamicVars["SeijaAmanojakuPower"].IntValue, "Amanojaku");
            Equal(6, f.Give<SeijaContradiction>(true).DynamicVars["SeijaContradictionPower"].IntValue, "Contradiction");
            Equal(true, f.Give<SeijaRebellion>(true).Keywords.Contains(CardKeyword.Innate), "Rebellion");
            Equal(true, f.Give<SeijaSwapRanks>(true).Keywords.Contains(CardKeyword.Retain), "Swap Ranks");
            Equal((2, 1), (f.Give<SeijaTwoFaces>(true).EnergyCost.Canonical, f.Give<SeijaGensokyoOverturned>(true).EnergyCost.Canonical), "costs");
            return Task.CompletedTask;
        });
    }
}
