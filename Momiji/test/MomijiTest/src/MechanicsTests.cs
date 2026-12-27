using MegaCrit.Sts2.Core.Models.Relics;

namespace MomijiTest;

/// <summary>Règles du Guet, du Flair, de la Riposte et de la Promotion, vérifiées une par une dans un vrai combat.</summary>
public static class MechanicsTests
{
    private static Creature Foe => Bench.Enemies[0];
    private static Creature Other => Bench.Enemies[1];

    public static async Task Run()
    {
        await Bench.StartRun();
        await Test("scout keeps, discards and spots", Case0);
        await Test("scout reshuffles an empty draw pile", Case1);
        await Test("spotted bonuses", Case2);
        await Test("cliff dive and ambush are cheaper while spotted", Case3);
        await Test("scent adds to the first hit only, then drops by 1", Case4);
        await Test("weak does not reduce scent", ScentWeak);
        await Test("scent on every enemy, reaping arc keeps it", Case5);
        await Test("white wolf form keeps scent", Case6);
        await Test("riposte strikes back when the hit is blocked, even in part", Case7);
        await Test("riposte lasts one enemy turn", Case8);
        await Test("retaliation, maple aegis, marked territory", Case9);
        await Test("pawn promotes on the first play, replay counts", Case10);
        await Test("every piece promotes in hand", Case11);
        await Test("grandmaster replays pieces", Case12);
        await Test("checkmate counts promoted pieces", Case13);
        await Test("vigilance scouts before the draw", Case14);
        await Test("farseeing eyes, hunting instinct, echoing step", Case15);
        await Test("falling leaves", Case16);
        await Test("apex predator, pack leader, smell of blood", Case17);
        await Test("stand vigil keeps the hand", Case18);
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

    private static void Keep() => Bench.Selector.Next = (_, _, _) => [];

    public static async Task FillDraw(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await Bench.Give<StrikeMomiji>(PileType.Draw);
        }
    }

    /// <summary>Un coup d'attaque ennemi sur Momiji.</summary>
    public static Task Attack(Creature enemy, int amount) => CreatureCmd.Damage(Bench.Ctx, Bench.Hero, amount, ValueProp.Move, enemy);

    private static async Task Case0()
    {
        await FillDraw(6);
        CardModel[] top = PileType.Draw.GetPile(Bench.Me).Cards.Take(3).ToArray();
        Bench.Selector.Next = (list, _, _) => [list[1]];
        await ScoutCmd.Scout(Bench.Ctx, Bench.Me, 3);
        Report.Equal("discarded", PileType.Discard, top[1].Pile!.Type);
        Report.Check("kept ones are Spotted, on top", ScoutCmd.IsSpotted(top[0]) && ScoutCmd.IsSpotted(top[2]) && !ScoutCmd.IsSpotted(top[1]) && PileType.Draw.GetPile(Bench.Me).Cards[0] == top[0]);
        await CardPileCmd.Draw(Bench.Ctx, 2m, Bench.Me);
        Report.Check("still Spotted in hand", ScoutCmd.IsSpotted(top[0]));
        await CardCmd.Discard(Bench.Ctx, top[0]);
        Report.Check("no longer Spotted once discarded", !ScoutCmd.IsSpotted(top[0]));
    }

    private static async Task Case1()
    {
        await Bench.Give<StrikeMomiji>(PileType.Discard);
        Keep();
        Report.Equal("one card seen", 1, (await ScoutCmd.Scout(Bench.Ctx, Bench.Me, 3)).Count);
    }

    private static async Task Case2()
    {
        await FillDraw(3);
        Pounce pounce = await Bench.Give<Pounce>(PileType.Hand);
        ScoutCmd.Spot(pounce);
        await Bench.Play(pounce);
        Report.Equal("Pounce draws", 1, Bench.Pile(PileType.Hand));
        HuntersPatience patience = await Bench.Give<HuntersPatience>(PileType.Hand);
        ScoutCmd.Spot(patience);
        int lost = Bench.Lost(Foe);
        await Bench.Play(patience);
        Report.Equal("Hunter's Patience hits 3 times", lost + 24, Bench.Lost(Foe));
    }

    private static async Task Case3()
    {
        CliffDive dive = await Bench.Give<CliffDive>(PileType.Draw);
        ScoutCmd.Spot(dive);
        await CardPileCmd.Draw(Bench.Ctx, 1m, Bench.Me);
        Report.Equal("cost", 0, dive.EnergyCost.GetAmountToSpend());
        CliffDive inHand = await Bench.Give<CliffDive>(PileType.Hand);
        Report.Equal("not Spotted: 3", 3, inHand.EnergyCost.GetAmountToSpend());
        ScoutCmd.Spot(inHand);
        Report.Equal("Spotted in hand, not drawn: 0", 0, inHand.EnergyCost.GetAmountToSpend());
        Ambush ambush = await Bench.Give<Ambush>(PileType.Hand);
        ScoutCmd.Spot(ambush);
        Report.Equal("Ambush Spotted: 1", 1, ambush.EnergyCost.GetAmountToSpend());
    }

    private static async Task Case4()
    {
        await Bench.Power<ScentPower>(Foe, 5);
        await Bench.Play(await Bench.Give<DoubleCut>(PileType.Hand));
        Report.Equal("5 + 5 + 5", 15, Bench.Lost(Foe));
        Report.Equal("4 left", 4, Bench.Amount<ScentPower>(Foe));
        await Bench.Play(await Bench.Give<StrikeMomiji>(PileType.Hand));
        Report.Equal("6 + 4 more", 25, Bench.Lost(Foe));
    }

    private static async Task ScentWeak()
    {
        await Bench.Power<WeakPower>(Bench.Hero, 1);
        await Bench.Power<ScentPower>(Foe, 5);
        await Bench.Play(await Bench.Give<StrikeMomiji>(PileType.Hand));
        Report.Equal("Weak Strike 6 x 0.75 = 4, + 5 Scent", 9, Bench.Lost(Foe));
    }

    private static async Task Case5()
    {
        await Bench.Power<ScentPower>(Foe, 3);
        await Bench.Power<ScentPower>(Other, 2);
        await Bench.Play(await Bench.Give<ReapingArc>(PileType.Hand));
        Report.Equal("first enemy 9 + 3", 12, Bench.Lost(Foe));
        Report.Equal("second enemy 9 + 2", 11, Bench.Lost(Other));
        Report.Equal("Scent kept", 3, Bench.Amount<ScentPower>(Foe));
        await Bench.Play(await Bench.Give<WideSweep>(PileType.Hand));
        Report.Equal("Wide Sweep lowers it", 2, Bench.Amount<ScentPower>(Foe));
    }

    private static async Task Case6()
    {
        await Bench.Power<WhiteWolfFormPower>(Bench.Hero, 1);
        await Bench.Power<ScentPower>(Foe, 3);
        await Bench.Play(await Bench.Give<StrikeMomiji>(PileType.Hand));
        Report.Equal("Scent kept", 3, Bench.Amount<ScentPower>(Foe));
    }

    private static async Task Case7()
    {
        await Bench.Power<RipostePower>(Bench.Hero, 4);
        await CreatureCmd.GainBlock(Bench.Hero, 10m, ValueProp.Unpowered, null);
        await Attack(Foe, 6);
        Report.Equal("fully blocked", 4, Bench.Lost(Foe));
        await Attack(Foe, 6);
        Report.Equal("partly blocked strikes back too", 8, Bench.Lost(Foe));
        await Attack(Foe, 6);
        Report.Equal("no Block, no Riposte", 8, Bench.Lost(Foe));
        await Bench.Power<ScentPower>(Foe, 5);
        await CreatureCmd.GainBlock(Bench.Hero, 10m, ValueProp.Unpowered, null);
        await Attack(Foe, 6);
        Report.Equal("Riposte does not use Scent", 12, Bench.Lost(Foe));
        Report.Equal("Scent untouched", 5, Bench.Amount<ScentPower>(Foe));
    }

    private static async Task Case8()
    {
        await FillDraw(12);
        await Bench.Power<RipostePower>(Bench.Hero, 4);
        await Bench.EndTurn();
        Report.Equal("gone", 0, Bench.Amount<RipostePower>(Bench.Hero));
        await Bench.Power<ImmovableGuardPower>(Bench.Hero, 1);
        await Bench.Power<GuardStancePower>(Bench.Hero, 3);
        await Bench.Power<RipostePower>(Bench.Hero, 4);
        await Bench.EndTurn();
        Report.Equal("kept by Immovable Guard, plus Guard Stance", 7, Bench.Amount<RipostePower>(Bench.Hero));
    }

    private static async Task Case9()
    {
        await Bench.Power<RetaliationPower>(Bench.Hero, 1);
        await Bench.Power<MapleAegisPower>(Bench.Hero, 3);
        await Bench.Power<MarkedTerritoryPower>(Bench.Hero, 2);
        await Bench.Power<HonedBladePower>(Bench.Hero, 2);
        await Bench.Power<RipostePower>(Bench.Hero, 4);
        Report.Equal("Honed Blade adds 2", 6, Bench.Amount<RipostePower>(Bench.Hero));
        await CreatureCmd.GainBlock(Bench.Hero, 20m, ValueProp.Unpowered, null);
        await Attack(Foe, 5);
        Report.Check("only the attacker is hit back", Bench.Lost(Foe) == 6 && Bench.Lost(Other) == 0, $"{Bench.Lost(Foe)} and {Bench.Lost(Other)}");
        Report.Equal("Block 20 - 5 + 3", 18, Bench.Hero.Block);
        Report.Equal("attacker marked", 2, Bench.Amount<ScentPower>(Foe));
        await Bench.Hero.GetPower<RetaliationPower>()!.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
        Report.Check("Retaliation: Riposte to every enemy at the end of the turn", Bench.Lost(Foe) == 12 && Bench.Lost(Other) == 6,
            $"{Bench.Lost(Foe)} and {Bench.Lost(Other)}");
    }

    private static async Task Case10()
    {
        Pawn pawn = await Bench.Give<Pawn>(PileType.Hand, upgraded: true);
        await Bench.Play(pawn);
        CardModel? tokin = PileType.Discard.GetPile(Bench.Me).Cards.SingleOrDefault();
        Report.Check("Tokin+ in the discard pile", tokin is Tokin { IsUpgraded: true }, tokin?.Id.Entry ?? "nothing");

        await Bench.Clear();
        Lance lance = await Bench.Give<Lance>(PileType.Hand);
        Lance second = await Bench.Give<Lance>(PileType.Hand);
        await Bench.Play(await Bench.Give<ReadTheBoard>(PileType.Hand));
        Report.Equal("Read the Board: power applied", 1, Bench.Amount<ReadTheBoardPower>(Bench.Hero));
        await Bench.Play(await Bench.Give<BloodScent>(PileType.Hand));
        Report.Equal("Read the Board: a Power is played once", 1, Bench.Amount<BloodScentPower>(Bench.Hero));
        Report.Equal("Read the Board: kept for the next Attack or Skill", 1, Bench.Amount<ReadTheBoardPower>(Bench.Hero));
        await Bench.Play(lance);
        Report.Equal("Read the Board: next card played twice", 18, Bench.Lost(Foe));
        Report.Check("Lance promoted after its last play", PileType.Discard.GetPile(Bench.Me).Cards.Any(c => c is WhiteHorse));
        Report.Equal("Read the Board: used up by one card", 0, Bench.Amount<ReadTheBoardPower>(Bench.Hero));
        await Bench.Play(second);
        Report.Equal("Read the Board: the card after is played once", 27, Bench.Lost(Foe));

        await Bench.Clear();
        Rook rook = await Bench.Give<Rook>(PileType.Hand);
        await Bench.Play(await Bench.Give<ReadTheBoard>(PileType.Hand));
        await Bench.Play(rook);
        Report.Check("Rook needs 2 plays: Read the Board is enough", PileType.Discard.GetPile(Bench.Me).Cards.Any(c => c is DragonKing));
    }

    private static async Task Case11()
    {
        await Bench.Power<ShogiPassionPower>(Bench.Hero, 1);
        foreach (CardModel canonical in ModelDb.CardPool<MomijiCardPool>().AllCards.Where(c => c is PieceCard).ToList())
        {
            PieceCard piece = (PieceCard)await Bench.Give(canonical, PileType.Hand);
            Type form = piece.PromotedForm.GetType();
            int energy = Bench.Me.PlayerCombatState!.Energy;
            await PromotionCmd.Advance(Bench.Ctx, piece, 3);
            Report.Check($"{canonical.Id.Entry} becomes {form.Name}", PileType.Hand.GetPile(Bench.Me).Cards.Any(c => c.GetType() == form));
            Report.Equal("Shogi Passion energy", energy + 1, Bench.Me.PlayerCombatState.Energy);
        }
    }

    private static async Task Case12()
    {
        await Bench.Power<GrandmasterPower>(Bench.Hero, 1);
        await Bench.Play(await Bench.Give<Lance>(PileType.Hand));
        Report.Equal("Grandmaster: Lance played twice", 18, Bench.Lost(Foe));
        await Bench.Play(await Bench.Give<Tokin>(PileType.Hand));
        Report.Equal("Grandmaster: promoted Tokin played twice", 34, Bench.Lost(Foe));
        await Bench.Play(await Bench.Give<StrikeMomiji>(PileType.Hand));
        Report.Equal("Grandmaster: other cards once", 40, Bench.Lost(Foe));
    }

    private static async Task Case13()
    {
        await Bench.Give<Tokin>(PileType.Discard);
        await Bench.Give<Lion>(PileType.Exhaust);
        await Bench.Play(await Bench.Give<Checkmate>(PileType.Hand));
        Report.Equal("24 + 2 x 8", 40, Bench.Lost(Foe));
    }

    private static async Task Case14()
    {
        await FillDraw(12);
        await Bench.Power<VigilancePower>(Bench.Hero, 2);
        await Bench.Power<SharpEyesPower>(Bench.Hero, 3);
        Keep();
        await Bench.EndTurn();
        Report.Equal("2 Spotted cards drawn", 2, ScoutCmd.SpottedInHand(Bench.Me));
        Report.Equal("Sharp Eyes 2 x 3", 6, Bench.Hero.Block);
    }

    private static async Task Case15()
    {
        await FillDraw(2);
        await Bench.Power<FarseeingEyesPower>(Bench.Hero, 1);
        await Bench.Power<HuntingInstinctPower>(Bench.Hero, 3);
        await Bench.Power<EchoingStepPower>(Bench.Hero, 1);
        await CardPileCmd.Draw(Bench.Ctx, 2m, Bench.Me);
        await Bench.Play(PileType.Hand.GetPile(Bench.Me).Cards[0]);
        Report.Equal("(6 + 3) x 2", 18, Bench.Lost(Foe));
        await Bench.Play(PileType.Hand.GetPile(Bench.Me).Cards[0]);
        Report.Equal("second card once", 27, Bench.Lost(Foe));
    }

    private static async Task Case16()
    {
        await FillDraw(5);
        await Bench.Power<FallingLeavesPower>(Bench.Hero, 4);
        await ScoutCmd.Scout(Bench.Ctx, Bench.Me, 3);
        Report.Equal("3 discarded x 4", 12, Bench.Enemies.Sum(Bench.Lost));
    }

    private static async Task Case17()
    {
        await Bench.Power<ApexPredatorPower>(Bench.Hero, 1);
        await Bench.Power<PackLeaderPower>(Bench.Hero, 2);
        await Bench.Power<BloodScentPower>(Bench.Hero, 1);
        await Bench.Play(await Bench.Give<Encircle>(PileType.Hand));
        Report.Equal("4 + 1 Scent", 5, Bench.Amount<ScentPower>(Foe));
        Report.Equal("Strength once", 1, Bench.Amount<StrengthPower>(Bench.Hero));
        Report.Equal("Block once per enemy", 2 * Bench.Enemies.Count, Bench.Hero.Block);
    }

    private static async Task Case18()
    {
        await FillDraw(12);
        CardModel kept = await Bench.Give<StrikeMomiji>(PileType.Hand);
        await Bench.Play(await Bench.Give<StandVigil>(PileType.Hand));
        await Bench.EndTurn();
        Report.Check("still in hand and Spotted", kept.Pile?.Type == PileType.Hand && ScoutCmd.IsSpotted(kept));
    }
}
