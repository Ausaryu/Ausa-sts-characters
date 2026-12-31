using System.Collections;
using System.Reflection;

namespace SeijaTest;

/// <summary>L'effet chiffré de chaque carte, de base et améliorée, sur chaque face, joué dans le vrai jeu.</summary>
public static class EffectTests
{
    private sealed record Effect(int Damage = 0, int Block = 0, int Other = 0, int Draw = 0, int Energy = 0, int Weak = 0, int Vulnerable = 0, string Self = "");

    private static int s_index, s_shard, s_shards;

    /// <summary>Joue la carte après ce nombre de bascules, et compare tout ce qu'elle a fait au combat.</summary>
    private static async Task Card<T>(int flips, Effect normal, Effect upgraded, int cost = 1, bool flipsAfter = false, bool underdog = true, int? upgradedCost = null)
        where T : CardModel
    {
        if (s_index++ % s_shards != s_shard)
        {
            return;
        }

        foreach (bool up in new[] { false, true })
        {
            string name = $"{typeof(T).Name}{(up ? "+" : "")} after {flips} flips";
            int price = up ? upgradedCost ?? cost : cost;
            try
            {
                await Reset();
                await CreatureCmd.SetCurrentHp(Bench.Hero, underdog ? Bench.Hp - 1 : Bench.Hp);
                for (int i = 0; i < 6; i++) await Bench.Give<DefendSeija>(PileType.Draw);
                for (int i = 0; i < flips; i++) await Sense.Flip(Bench.Ctx, Bench.Me);
                CardModel card = await Bench.Give<T>(PileType.Hand, up);
                Report.Equal($"{name}: cost", price, card.EnergyCost.GetAmountToSpend());
                int energy = Bench.Me.PlayerCombatState!.Energy - price;
                Report.Check($"{name}: played", await Bench.Play(card));
                Creature enemy = Bench.Enemies[0];
                Effect actual = new(
                    Bench.Lost(enemy), Bench.Hero.Block, Bench.Lost(Bench.Enemies[1]), Bench.Pile(PileType.Hand),
                    Bench.Me.PlayerCombatState.Energy - energy, Bench.Amount<WeakPower>(enemy), Bench.Amount<VulnerablePower>(enemy),
                    string.Join(", ", Bench.Hero.Powers.Where(p => p is not SeijaReversedPower).Select(p => $"{p.GetType().Name.Replace("Power", "")} {p.Amount}")));
                Report.Equal($"{name}: effect", up ? upgraded : normal, actual);
                Report.Equal($"{name}: flips", flips + (flipsAfter || card is TwoFacedCard ? 1 : 0), Sense.FlipsThisTurn(Bench.Me));
            }
            catch (Exception e)
            {
                Report.Check(name, false, e.ToString());
            }

            List<string> errors = Report.TakeErrors();
            if (errors.Count > 0) Report.Check($"{name}: no error logged", false, string.Join(" || ", errors));
        }
    }

    private static async Task Faces<T>(Effect upright, Effect uprightUp, Effect reversed, Effect reversedUp, int cost = 1)
        where T : TwoFacedCard
    {
        await Card<T>(0, upright, uprightUp, cost);
        await Card<T>(1, reversed, reversedUp, cost);
        await Card<T>(2, upright, uprightUp, cost);
    }

    /// <summary>Un combat vidé, à l'Endroit, dont le compte de bascules repart de zéro sans passer de tour.</summary>
    public static async Task Reset()
    {
        if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
        {
            await Bench.Fight();
        }

        await Bench.Clear();
        object flips = typeof(Sense).GetField("s_flips", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        flips.GetType().GetMethod("Remove", [typeof(PlayerCombatState)])!.Invoke(flips, [Bench.Me.PlayerCombatState]);
    }

    public static async Task Run(string shard)
    {
        (s_shard, s_shards) = (int.Parse(shard.Split('/')[0]), int.Parse(shard.Split('/')[1]));
        await Bench.StartRun();
        await Bench.Fight();
        Report.TakeErrors();
        await Card<StrikeSeija>(0, new(6), new(9));
        await Card<DefendSeija>(1, new(0, 5), new(0, 8));
        await Faces<SeijaReverseNeedle>(new(6), new(8), new(9), new(12));
        await Faces<SeijaElusiveCloth>(new(0, 5), new(0, 7), new(0, 8), new(0, 11));
        await Faces<SeijaMirrorDanmaku>(new(5, Other: 5), new(7, Other: 7), new(8, Other: 8), new(11, Other: 11));
        await Card<SeijaInvertedKick>(0, new(8), new(11));
        await Card<SeijaInvertedKick>(1, new(8, Draw: 1), new(11, Draw: 1));
        await Card<SeijaFallUpward>(0, new(14), new(19), 2, true);
        await Faces<SeijaStuckOutTongue>(new(3, Weak: 1), new(6, Weak: 1), new(3, Vulnerable: 1), new(6, Vulnerable: 1), 0);
        await Card<SeijaDoubleTalk>(0, new(10), new(14));
        await Faces<SeijaReverseHierarchy>(new(0, 4, Draw: 1), new(0, 7, Draw: 1), new(0, 11), new(0, 14));
        await Card<SeijaRiftUmbrella>(0, new(0, 4), new(0, 7), 0, true);
        await Card<SeijaRiftUmbrella>(1, new(0, 4), new(0, 7), 0);
        await Card<SeijaChangeOfHeart>(1, new(0, 7), new(0, 10), 1, true);
        await Card<SeijaOutlawHideout>(0, new(0, 6), new(0, 9));
        await Card<SeijaOutlawHideout>(2, new(0, 11), new(0, 14));
        await Card<SeijaMockBow>(0, new(0, 5, Weak: 1), new(0, 8, Weak: 1));
        await Faces<SeijaEvilInTheMirror>(new(20), new(26), new(10, 12), new(13, 15), 2);
        await Card<SeijaNeedleRain>(0, new(5), new(7));
        await Card<SeijaNeedleRain>(3, new(20), new(28));
        await Card<SeijaOverturnEverything>(0, new(16, Other: 16), new(22, Other: 22), 3);
        await Card<SeijaOverturnEverything>(2, new(16, Other: 16), new(22, Other: 22), 1);
        await Faces<SeijaInvertedWorld>(new(Draw: 3), new(Draw: 4), new(Energy: 2), new(Energy: 2));
        await Card<SeijaWrongWayLabel>(0, new(Draw: 1), new(Draw: 2), 0);
        await Card<SeijaFeignedObedience>(0, new(0, 13, Draw: 2), new(0, 17, Draw: 2), 2);
        await Card<SeijaFeignedObedience>(1, new(0, 13), new(0, 17), 2);
        await Faces<SeijaDreamBow>(new(26), new(34), new(13, Draw: 3), new(18, Draw: 3), 2);
        await Card<SeijaGekokujo>(0, new(26), new(34), 2);
        await Card<SeijaGekokujo>(0, new(13), new(17), 2, underdog: false);
        await Card<SeijaInvertedCastle>(0, new(0, 14), new(0, 18), 2);
        await Card<SeijaInvertedCastle>(3, new(0, 29), new(0, 36), 2);
        await Faces<SeijaTrueReverseNeedle>(new(14), new(18), new(22), new(28));
        await Card<SeijaLowBlow>(0, new(7, Vulnerable: 1), new(10, Vulnerable: 1));
        await Card<SeijaLowBlow>(0, new(7), new(10), underdog: false);
        await Card<SeijaPettyTheft>(0, new(8, Draw: 1), new(11, Draw: 1));
        await Card<SeijaQuietNeedle>(0, new(12), new(16));
        await Card<SeijaQuietNeedle>(1, new(8), new(10));
        await Card<SeijaPinwheel>(0, new(4, Other: 4), new(6, Other: 6));
        await Card<SeijaPinwheel>(1, new(8, Other: 8), new(12, Other: 12));
        await Faces<SeijaSlapAndTickle>(new(10), new(13), new(5, 6), new(7, 8));
        await Faces<SeijaTumblingSky>(new(13, Other: 13), new(17, Other: 17), new(8, Other: 8, Weak: 1), new(11, Other: 11, Weak: 1), 2);
        await Faces<SeijaSchemingRetreat>(new(0, 8), new(0, 11), new(0, 4, Self: "EnergyNextTurn 1"), new(0, 7, Self: "EnergyNextTurn 1"));
        await Card<SeijaPlayDead>(0, new(0, 7, Self: "DrawCardsNextTurn 1"), new(0, 10, Self: "DrawCardsNextTurn 1"));
        await Card<SeijaPlayDead>(1, new(0, 7), new(0, 10));
        await Card<SeijaBottomsUp>(0, new(0, 8), new(0, 11));
        await Card<SeijaLevelDown>(0, new(0, 3), new(0, 6), 0);
        await Faces<SeijaLooter>(new(12), new(16), new(5, Energy: 1), new(8, Energy: 1));
        await Card<SeijaStealTheCrown>(0, new(15), new(20), 2);
        await Faces<SeijaTurncoat>(new(Self: "Vigor 8"), new(Self: "Vigor 11"), new(0, 11), new(0, 14));
        await Faces<SeijaBadFaith>(new(0, 18), new(0, 23), new(0, 10, Weak: 2), new(0, 14, Weak: 2), 2);
        await Card<SeijaInsideOut>(0, new(Draw: 2), new(Draw: 3));
        await Card<SeijaBlameShift>(0, new(0, 8), new(0, 12));
        await Card<SeijaDregs>(0, new(Draw: 3), new(Draw: 4));
        await Card<SeijaStatusQuo>(0, new(Self: "SeijaStatusQuo 5"), new(Self: "SeijaStatusQuo 7"));
        await Card<SeijaPendulum>(0, new(Self: "SeijaPendulum 1"), new(Self: "SeijaPendulum 1"));
        await Card<SeijaLawOfTheSmall>(0, new(Self: "SeijaLawOfTheSmall 3"), new(Self: "SeijaLawOfTheSmall 4"));
        await Faces<SeijaMirrorTrap>(new(0, 10), new(0, 13), new(0, 6, Self: "Reflect 1"), new(0, 9, Self: "Reflect 1"));
        await Faces<SeijaBackwash>(new(9, Other: 9), new(12, Other: 12), new(5, 8, 5), new(7, 10, 7));
        await Faces<SeijaVertigo>(new(Draw: 1, Weak: 2), new(Draw: 1, Weak: 3), new(Draw: 1, Vulnerable: 2), new(Draw: 1, Vulnerable: 3));
        await Faces<SeijaPlungingDive>(new(19), new(25), new(11, Vulnerable: 2), new(15, Vulnerable: 2), 2);
        await Card<SeijaRabble>(0, new(5), new(5));
        await Card<SeijaRecoil>(0, new(17, Self: "Vulnerable 1"), new(22, Self: "Vulnerable 1"));
        await Card<SeijaBoomerang>(0, new(11), new(15));
        await Card<SeijaLongGrudge>(0, new(14), new(18), 2);
        await Card<SeijaCorneredRat>(0, new(0, 8), new(0, 11));
        await Card<SeijaFalseSurrender>(0, new(0, 14, Self: "Weak 1"), new(0, 18, Self: "Weak 1"));
        await Card<SeijaDoubleAgent>(0, new(Self: "SeijaDoubleAgent 1"), new(Self: "SeijaDoubleAgent 1"), upgradedCost: 0);
        await Faces<SeijaSkyDrop>(new(28, Other: 28), new(36, Other: 36), new(15, 15, 15), new(19, 19, 19), 3);
        await Faces<SeijaAmbush>(new(16), new(21), new(7, Self: "Strength 1"), new(11, Self: "Strength 1"));
        await Faces<SeijaGhostLantern>(new(Draw: 3), new(Draw: 4), new(0, 15), new(0, 19));
        await Card<SeijaRegicide>(0, new(52), new(58), 2);
        await Card<SeijaThousandNeedles>(0, new(6), new(6));
        await Card<SeijaThousandNeedles>(3, new(12), new(15));
        await Card<SeijaCalmBeforeTheStorm>(0, new(27), new(36), 2);
        await Card<SeijaCalmBeforeTheStorm>(1, new(9), new(12), 2);
        await Card<SeijaMalletBlow>(0, new(8), new(8), 2);
        await Card<SeijaMagicBomb>(0, new(36, Other: 36), new(48, Other: 48), 3, true);
        await Card<SeijaStandYourGround>(0, new(0, 16, Self: "Blur 1"), new(0, 21, Self: "Blur 1"), 2);
        await Card<SeijaStandYourGround>(1, new(0, 16), new(0, 21), 2);
        await Card<SeijaDecoyDoll>(0, new(Self: "Buffer 1"), new(Self: "Buffer 1"), 2, upgradedCost: 1);
        await Card<SeijaMomentum>(0, new(Self: "SeijaMomentum 2"), new(Self: "SeijaMomentum 3"));
        await Card<SeijaSpite>(0, new(Self: "SeijaSpite 6"), new(Self: "SeijaSpite 9"));
        await Card<SeijaStubbornness>(0, new(Self: "SeijaStubbornness 1"), new(Self: "SeijaStubbornness 1"), 2, upgradedCost: 1);
        await Card<SeijaAnarchy>(0, new(Self: "SeijaAnarchy 1"), new(Self: "SeijaAnarchy 1"), 3, upgradedCost: 2);
        await Card<SeijaImmovable>(0, new(Self: "SeijaImmovable 2"), new(Self: "SeijaImmovable 3"), 2);
        await Card<SeijaMirrorWorld>(0, new(Self: "SeijaMirrorWorld 1"), new(Self: "SeijaMirrorWorld 1"), 2, upgradedCost: 1);
        await Card<SeijaFromBelow>(0, new(Self: "SeijaFromBelow 1"), new(Self: "SeijaFromBelow 1"), 2, upgradedCost: 1);
        await Card<SeijaPeckingOrder>(0, new(Self: "SeijaPeckingOrder 6"), new(Self: "SeijaPeckingOrder 9"));
    }
}
