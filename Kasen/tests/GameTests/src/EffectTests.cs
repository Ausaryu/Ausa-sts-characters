using System.Reflection;

namespace KasenTest;

/// <summary>L'effet chiffré de chaque carte, de base et améliorée, joué dans le vrai jeu.</summary>
public static class EffectTests
{
    /// <summary>Ce qu'une carte change. Les PV et l'énergie sont des écarts, le reste l'état final. Self : les pouvoirs du joueur.</summary>
    private sealed record Effect(
        int Damage = 0, int Block = 0, int Other = 0, int Draw = 0, int Energy = 0, int Weak = 0, int Vulnerable = 0, int Grip = 0,
        int Tired = 0, int Hp = 0, string Self = "");

    private static readonly HashSet<Type> s_tested = [];
    private static int s_index, s_shard, s_shards;

    /// <summary>Joue la carte dans la situation donnée, et compare tout ce qu'elle a fait au combat.</summary>
    private static async Task Card<T>(Effect normal, Effect upgraded, int cost = 1, int? upgradedCost = null, Func<Task>? given = null)
        where T : CardModel
    {
        s_tested.Add(typeof(T));
        if (s_index++ % s_shards != s_shard)
        {
            return;
        }

        foreach (bool up in new[] { false, true })
        {
            string name = typeof(T).Name + (up ? "+" : "");
            int price = up ? upgradedCost ?? cost : cost;
            try
            {
                await Reset();
                await CreatureCmd.SetCurrentHp(Bench.Hero, Bench.Hp - 100);
                for (int i = 0; i < 6; i++) await Bench.Give<DefendKasen>(PileType.Draw);
                if (given != null) await given();
                CardModel card = await Bench.Give<T>(PileType.Hand, up);
                Report.Equal($"{name}: cost", price, card.EnergyCost.GetAmountToSpend());
                int energy = Bench.Me.PlayerCombatState!.Energy - price;
                Report.Check($"{name}: played", await Bench.Play(card));
                Creature enemy = Bench.Enemies[0];
                Effect actual = new(
                    Bench.Lost(enemy), Bench.Hero.Block, Bench.Lost(Bench.Enemies[1]), Bench.Pile(PileType.Hand),
                    Bench.Me.PlayerCombatState.Energy - energy, Bench.Amount<WeakPower>(enemy), Bench.Amount<VulnerablePower>(enemy),
                    Bench.Amount<KasenHoldPower>(enemy), Pack.Of(Bench.Me).Count(animal => animal.IsTired), Bench.Hero.CurrentHp - (Bench.Hp - 100),
                    string.Join(", ", Bench.Hero.Powers.Select(p => $"{p.GetType().Name.Replace("Power", "")} {p.Amount}")));
                Report.Equal($"{name}: effect", up ? upgraded : normal, actual);
            }
            catch (Exception e)
            {
                Report.Check(name, false, e.ToString());
            }

            List<string> errors = Report.TakeErrors();
            if (errors.Count > 0) Report.Check($"{name}: no error logged", false, string.Join(" || ", errors));
        }
    }

    /// <summary>Un combat vidé, sans animal ni souvenir d'un vœu.</summary>
    public static async Task Reset()
    {
        if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
        {
            await Bench.Fight();
        }

        await Bench.Clear();
        await Bench.Bonds();
        object records = typeof(Vows).GetField("s_records", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        records.GetType().GetMethod("Remove", [typeof(PlayerCombatState)])!.Invoke(records, [Bench.Me.PlayerCombatState]);
    }

    private static Task Tiger() => Bench.Bonds(ModelDb.Relic<KasenTiger>());

    private static Task TigerAndEagle() => Bench.Bonds(ModelDb.Relic<KasenTiger>(), ModelDb.Relic<KasenEagle>());

    private static async Task TiredTiger()
    {
        await Tiger();
        Pack.Of(Bench.Me).Single().IsTired = true;
    }

    private static Task Held() => Bench.Power<KasenHoldPower>(Bench.Enemies[0], 4);

    private static Task Vow() => Bench.Power<KasenVowFastingPower>(Bench.Hero, 1);

    private static async Task Lapsed()
    {
        await Vow();
        await Vows.Break(Bench.Ctx, Bench.Me);
    }

    public static async Task Run(string shard)
    {
        s_shard = int.Parse(shard.Split('/')[0]);
        s_shards = int.Parse(shard.Split('/')[1]);
        await Bench.StartRun();
        await Bench.Fight();
        Report.TakeErrors();

        await Card<StrikeKasen>(new(6), new(9));
        await Card<DefendKasen>(new(Block: 5), new(Block: 8));
        await Card<KasenArmLaunch>(new(5, Weak: 1, Grip: 2), new(7, Weak: 1, Grip: 3));
        await Card<KasenWhistle>(new(7, 3, Tired: 1), new(7, 6, Tired: 1), given: Tiger);
        await Card<KasenArmRestored>(new(12, Weak: 1, Grip: 5), new(16, Weak: 1, Grip: 7));
        await Card<KasenBeastProcession>(new(7, 6, Draw: 1), new(7, 6, Draw: 2), given: TigerAndEagle);

        await Card<KasenClawsOut>(new(7), new(9), given: Tiger);
        await Card<KasenClawsOut>(new(11, Tired: 1), new(15, Tired: 1), given: TiredTiger);
        await Card<KasenShelteringWing>(new(Block: 8), new(Block: 11), given: Tiger);
        await Card<KasenHeel>(new(7, Tired: 1), new(7, Tired: 1), cost: 0, given: Tiger);
        await Card<KasenTreat>(new(Draw: 1), new(Draw: 2), given: TiredTiger);
        await Card<KasenFollowTrail>(new(Draw: 1, Vulnerable: 1), new(Draw: 1, Vulnerable: 2));
        await Card<KasenJointCharge>(new(11, Tired: 1), new(14, Tired: 1), given: Tiger);
        await Card<KasenBeatTheBushes>(new(6, Other: 6), new(9, Other: 9), given: Tiger);
        await Card<KasenTigerLeap>(new(19, Tired: 1), new(23, Tired: 1), cost: 2, given: Tiger);
        await Card<KasenEagleCry>(new(7, Weak: 1, Tired: 1), new(7, Weak: 2, Tired: 1), given: Tiger);
        await Card<KasenQuickLightning>(new(8, Other: 8), new(12, Other: 12));
        await Card<KasenMistBreath>(new(Weak: 2, Vulnerable: 1), new(Weak: 3, Vulnerable: 2));
        await Card<KasenCrossedAttack>(new(7, 6, Tired: 2), new(7, 6, Tired: 2), cost: 2, upgradedCost: 1, given: TigerAndEagle);
        await Card<KasenEarnedRest>(new(Block: 9), new(Block: 12), given: TiredTiger);
        await Card<KasenTraining>(new(Self: "KasenTireless 2"), new(Self: "KasenTireless 3"));
        await Card<KasenRideTiger>(new(6, 6, Tired: 1), new(8, 8, Tired: 1), given: TiredTiger);
        await Card<KasenSkyEye>(new(Draw: 2), new(Draw: 3), given: Tiger);
        await Card<KasenSecondWind>(new(), new(), cost: 0, given: TiredTiger);
        await Card<KasenBeastTongue>(new(7, 4, Draw: 1, Tired: 1), new(7, 7, Draw: 1, Tired: 1), given: Tiger);
        await Card<KasenPackMeal>(new(Energy: 2), new(Energy: 2), upgradedCost: 0, given: Tiger);
        await Card<KasenHuntingInstinct>(new(Self: "KasenHunting 3"), new(Self: "KasenHunting 4"));
        await Card<KasenWholePack>(new(15, 6, Tired: 2), new(20, 6, Tired: 2), cost: 2, given: TigerAndEagle);
        await Card<KasenMountainQueen>(new(Self: "KasenMountain 1"), new(Self: "KasenMountain 1"), cost: 2, upgradedCost: 1);
        await Card<KasenGrownDragon>(new(20, Other: 20, Vulnerable: 2), new(26, Other: 26, Vulnerable: 2), cost: 3);
        await Card<KasenLightningStorm>(new(Self: "KasenStorm 3"), new(Self: "KasenStorm 4"));
        await Card<KasenKingOfBeasts>(new(16), new(19), cost: 2, given: Tiger);
        await Card<KasenHeavenlyTalons>(new(13, 13), new(17, 17), cost: 2);
        await Card<KasenAbsoluteTrust>(new(Self: "KasenTrust 1"), new(Self: "KasenTrust 1"), cost: 2, upgradedCost: 1);
        await Card<KasenFourthPlace>(new(Self: "KasenFourthPlace 1"), new(Self: "KasenFourthPlace 1"), given: Tiger);
        await Card<KasenFinalHunt>(new(12), new(16), given: Tiger);

        await Card<KasenGrip>(new(Block: 5, Weak: 1, Grip: 3), new(Block: 7, Weak: 1, Grip: 4));
        await Card<KasenSnapBack>(new(12, 5), new(12, 9), given: Held);
        await Card<KasenTightBandage>(new(Block: 7, Grip: 5), new(Block: 9, Grip: 6), given: Held);
        await Card<KasenTrip>(new(7, Vulnerable: 1), new(9, Vulnerable: 2));
        await Card<KasenHermitSlap>(new(4, Weak: 1), new(7, Weak: 1), cost: 0);
        await Card<KasenBoulderToss>(new(13, Weak: 1, Grip: 2), new(17, Weak: 1, Grip: 3), cost: 2);
        await Card<KasenPressurePoints>(new(4, Grip: 6), new(6, Grip: 7), given: Held);
        await Card<KasenVise>(new(Weak: 1, Vulnerable: 1, Grip: 5), new(Weak: 1, Vulnerable: 1, Grip: 7));
        await Card<KasenChangeGrip>(new(Draw: 1, Weak: 1, Grip: 1), new(Draw: 1, Weak: 1, Grip: 3), cost: 0);
        await Card<KasenDrag>(new(7, Vulnerable: 2, Grip: 5), new(11, Vulnerable: 2, Grip: 5), given: Held);
        await Card<KasenDrag>(new(9), new(13));
        await Card<KasenFlyingBandages>(new(5, Other: 5, Weak: 1), new(8, Other: 8, Weak: 1));
        await Card<KasenSmother>(new(Weak: 4, Vulnerable: 4), new(Weak: 4, Vulnerable: 4), cost: 2, upgradedCost: 1);
        await Card<KasenFingerMarks>(new(9, Grip: 4), new(14, Grip: 4), given: Held);
        await Card<KasenPhantomBlow>(new(7), new(9));
        await Card<KasenPhantomBlow>(new(12, Grip: 4), new(16, Grip: 4), given: Held);
        await Card<KasenAnchor>(new(Block: 10, Grip: 4), new(Block: 13, Grip: 4), given: Held);
        await Card<KasenLinenBrace>(new(Block: 12), new(Block: 15));
        await Card<KasenLinenBrace>(new(Block: 7, Grip: 4), new(Block: 10, Grip: 4), given: Held);
        await Card<KasenWanderingHand>(new(Draw: 2, Weak: 1, Grip: 2), new(Draw: 3, Weak: 1, Grip: 2));
        await Card<KasenCrush>(new(24), new(29), cost: 2, given: Held);
        await Card<KasenPinchedNerve>(new(Grip: 8), new(Grip: 8), upgradedCost: 0, given: Held);
        await Card<KasenOniArm>(new(18, Grip: 4), new(22, Grip: 4), cost: 2, given: Held);
        await Card<KasenHundredHands>(new(Self: "KasenHundred 6"), new(Self: "KasenHundred 9"), cost: 2);
        await Card<KasenBrokenSeal>(new(Weak: 1, Grip: 10), new(Weak: 1, Grip: 10), upgradedCost: 0);
        await Card<KasenMountainGrip>(new(Block: 20, Grip: 4), new(Block: 25, Grip: 4), cost: 2, given: Held);
        await Card<KasenTearOff>(new(24), new(24), cost: 2, upgradedCost: 1, given: Held);
        await Card<KasenLoneArm>(new(Self: "KasenLoneArm 1"), new(Self: "KasenLoneArm 2"));
        await Card<KasenForcefulReturn>(new(12, Other: 12, Draw: 1), new(12, Other: 12, Draw: 2), given: Held);
        await Card<KasenNoEscape>(new(Weak: 3, Vulnerable: 3), new(Weak: 3, Vulnerable: 3), cost: 2, upgradedCost: 1);
        await Card<KasenDebtOfFlesh>(new(Draw: 1, Energy: 2, Hp: -4), new(Draw: 2, Energy: 2, Hp: -4), cost: 0);

        await Card<KasenVowPatience>(new(Block: 7, Self: "KasenVowPatience 1"), new(Block: 7, Self: "KasenVowPatience 2"));
        await Card<KasenVowFasting>(new(Block: 3, Self: "KasenVowFasting 1"), new(Block: 6, Self: "KasenVowFasting 1"), cost: 0);
        await Card<KasenAblutions>(new(Block: 7), new(Block: 10));
        await Card<KasenAblutions>(new(Block: 7, Draw: 1, Self: "KasenVowFasting 1"), new(Block: 10, Draw: 1, Self: "KasenVowFasting 1"), given: Vow);
        await Card<KasenSmallLapse>(new(Draw: 1), new(Draw: 2), cost: 0);
        await Card<KasenSmallLapse>(new(Draw: 1, Energy: 1), new(Draw: 2, Energy: 1), cost: 0, given: Vow);
        await Card<KasenReprimand>(new(8, Weak: 1), new(10, Weak: 2));
        await Card<KasenMountainWalk>(new(Block: 6, Self: "DrawCardsNextTurn 1"), new(Block: 9, Self: "DrawCardsNextTurn 1"));
        await Card<KasenVowSilence>(new(Block: 8, Self: "KasenVowSilence 8"), new(Block: 10, Self: "KasenVowSilence 11"));
        await Card<KasenVowPalm>(new(9, Self: "KasenVowPalm 9"), new(12, Self: "KasenVowPalm 12"));
        await Card<KasenVowRestraint>(new(Block: 6, Self: "KasenVowRestraint 8"), new(Block: 8, Self: "KasenVowRestraint 11"));
        await Card<KasenLevitation>(new(Block: 7), new(Block: 9));
        await Card<KasenFeast>(new(Draw: 2), new(Draw: 3));
        await Card<KasenFeast>(new(Draw: 4), new(Draw: 5), given: Vow);
        await Card<KasenForbiddenSip>(new(Self: "Vigor 5"), new(Self: "Vigor 8"), cost: 0, given: Vow);
        await Card<KasenBadExcuse>(new(Block: 7), new(Block: 9));
        await Card<KasenBadExcuse>(new(Block: 14), new(Block: 18), given: Lapsed);
        await Card<KasenSermon>(new(Weak: 1, Vulnerable: 1), new(Weak: 1, Vulnerable: 1), upgradedCost: 0);
        await Card<KasenPrayerBeads>(new(Block: 6, Self: "KasenTireless 1"), new(Block: 9, Self: "KasenTireless 1"));
        await Card<KasenHermitageGate>(new(Block: 12, Self: "BlockNextTurn 6"), new(Block: 15, Self: "BlockNextTurn 8"), cost: 2);
        await Card<KasenBitterMedicine>(new(Block: 5, Hp: 4), new(Block: 5, Hp: 6));
        await Card<KasenCraneStep>(new(Block: 3), new(Block: 5), cost: 0);
        await Card<KasenCraneStep>(new(Block: 6, Self: "KasenVowFasting 1"), new(Block: 8, Self: "KasenVowFasting 1"), cost: 0, given: Vow);
        await Card<KasenOniGlint>(new(8), new(11));
        await Card<KasenOniGlint>(new(16), new(22), given: Lapsed);
        await Card<KasenThousandDays>(new(Self: "KasenThousand 6"), new(Self: "KasenThousand 9"));
        await Card<KasenEnlightenment>(new(Draw: 2, Energy: 2), new(Draw: 3, Energy: 2));
        await Card<KasenSageBody>(new(Self: "KasenSage 1"), new(Self: "KasenSage 1"), cost: 2, upgradedCost: 1);
        await Card<KasenOniNature>(new(Self: "KasenOniNature 1"), new(Self: "KasenOniNature 2"));
        await Card<KasenDrunkenNight>(new(Self: "Strength 2"), new(Self: "Strength 3"));
        await Card<KasenDrunkenNight>(new(Draw: 1, Self: "Strength 2"), new(Draw: 1, Self: "Strength 3"), given: Vow);
        await Card<KasenEternalVow>(new(Self: "KasenEternalVow 1"), new(Self: "KasenEternalVow 1"), cost: 2, upgradedCost: 1);
        await Card<KasenMedicineBox>(new(Hp: 6, Self: "Strength 1"), new(Hp: 9, Self: "Strength 1"));
        await Card<KasenBecomeOne>(new(Block: 12, Draw: 2), new(Block: 17, Draw: 2), cost: 2, given: TiredTiger);
        await Card<KasenSummitSilence>(new(Block: 8), new(Block: 12));
        await Card<KasenSummitSilence>(new(Block: 18, Self: "KasenVowFasting 1"), new(Block: 22, Self: "KasenVowFasting 1"), given: Vow);

        List<string> missing = CardTests.AllCards().Where(card => !s_tested.Contains(card.GetType())).Select(card => card.Id.Entry).ToList();
        Report.Check("every card has its numbers", missing.Count == 0, string.Join(", ", missing));
    }
}
