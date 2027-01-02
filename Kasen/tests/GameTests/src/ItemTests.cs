namespace KasenTest;

/// <summary>Chaque relique (obtenue seule, combat neuf) et chaque potion (par la file d'actions).</summary>
public static class ItemTests
{
    public static async Task Run()
    {
        await Bench.StartRun();
        Report.TakeErrors();
        await Relic<KasenRiceBall>(() =>
        {
            Report.Equal("Rice Ball: 1 Tireless", 1, Bench.Amount<KasenTirelessPower>(Bench.Hero));
            return Task.CompletedTask;
        });
        await Relic<KasenSpareBandage>(async () =>
        {
            KasenSpareBandage bandage = Bench.Me.Relics.OfType<KasenSpareBandage>().Single();
            await bandage.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
            Report.Equal("Spare Bandage: nothing with the arm home", 0, Bench.Hero.Block);
            await Arm.Hold(Bench.Ctx, Bench.Me, Bench.Enemies[0], 2, null);
            await bandage.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
            Report.Equal("Spare Bandage: 3 Block with the arm away", 3, Bench.Hero.Block);
        });
        await Relic<KasenStrawBell>(async () =>
        {
            await Vows.Take<KasenVowFastingPower>(Bench.Ctx, Bench.Me, 1, await Bench.Give<KasenVowFasting>(PileType.Hand));
            await Vows.Current(Bench.Me)!.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
            Report.Equal("Straw Bell: 5 Block for a kept Vow", 5, Bench.Hero.Block);
        });
        await Relic<KasenTrainingWeights>(() =>
        {
            Creature strongest = Bench.Enemies.MaxBy(enemy => enemy.CurrentHp)!;
            Report.Equal("Training Weights: 3 Grip on the strongest", 3, Bench.Amount<KasenHoldPower>(strongest));
            return Task.CompletedTask;
        });
        await Relic<KasenMeasuringBox>(async () =>
        {
            await Vows.Take<KasenVowFastingPower>(Bench.Ctx, Bench.Me, 1, await Bench.Give<KasenVowFasting>(PileType.Hand));
            await Vows.Break(Bench.Ctx, Bench.Me);
            await Vows.Break(Bench.Ctx, Bench.Me);
            Report.Equal("Measuring Box: 5 Vigor for one Lapse", 5, Bench.Amount<VigorPower>(Bench.Hero));
        });
        await Relic<KasenShedScale>(() =>
        {
            Report.Check("Shed Scale: 1 Weak and 1 Vulnerable on everyone",
                Bench.Enemies.All(enemy => Bench.Amount<WeakPower>(enemy) == 1 && Bench.Amount<VulnerablePower>(enemy) == 1));
            return Task.CompletedTask;
        });
        await Relic<KasenSweetsBag>(async () =>
        {
            foreach (Creature creature in Bench.Enemies.Append(Bench.Hero)) await CreatureCmd.SetMaxAndCurrentHp(creature, Bench.Hp);
            await Bench.EndTurn();
            Report.Equal("Bag of Sweets: nothing on turn 2", 0, Bench.Enemies.Sum(Bench.Lost));
            await Bench.EndTurn();
            Report.Equal("Bag of Sweets: an Order on turn 3, by the arm", 5, Bench.Enemies.Sum(Bench.Lost));
        });

        foreach (RelicModel relic in Bench.Me.Relics.ToList())
        {
            await RelicCmd.Remove(relic);
        }
        await Potion<KasenBeastTonic>(null, async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenTiger>());
            Pack.Of(Bench.Me).Single().IsTired = true;
        }, () => Report.Equal("Beast Tonic", (1, 2), (Pack.Ready(Bench.Me).Count, Bench.Amount<KasenTirelessPower>(Bench.Hero))));
        await Potion<KasenGrippingBalm>(Bench.Enemies[0], () => Task.CompletedTask,
            () => Report.Equal("Gripping Balm", 7, Bench.Amount<KasenHoldPower>(Bench.Enemies[0])));
        await Potion<KasenHundredRemedies>(null, () => CreatureCmd.SetCurrentHp(Bench.Hero, Bench.Hp - 100),
            () => Report.Equal("Hundred Remedies", (85, 2), (Bench.Lost(Bench.Hero), Bench.Amount<StrengthPower>(Bench.Hero))));
    }

    private static async Task Relic<T>(Func<Task> body) where T : RelicModel
    {
        string name = "relic " + typeof(T).Name;
        try
        {
            foreach (RelicModel relic in Bench.Me.Relics.ToList())
            {
                await RelicCmd.Remove(relic);
            }
            await RelicCmd.Obtain<T>(Bench.Me);
            await Bench.Fight();
            await body().WaitAsync(TimeSpan.FromSeconds(60));
        }
        catch (Exception e)
        {
            Report.Check(name, false, e.ToString());
        }
        List<string> errors = Report.TakeErrors();
        Report.Check(name + ": no error logged", errors.Count == 0, string.Join(" || ", errors));
    }

    private static async Task Potion<T>(Creature? target, Func<Task> given, Action check) where T : PotionModel
    {
        string name = "potion " + typeof(T).Name;
        try
        {
            await Bench.Clear();
            await given();
            PotionModel potion = ModelDb.Potion<T>().ToMutable();
            await PotionCmd.TryToProcure(potion, Bench.Me);
            potion.EnqueueManualUse(target ?? Bench.Hero);
            await Bench.Settle();
            check();
            Report.Check(name + ": consumed", !Bench.Me.Potions.Contains(potion));
        }
        catch (Exception e)
        {
            Report.Check(name, false, e.ToString());
        }
        List<string> errors = Report.TakeErrors();
        Report.Check(name + ": no error logged", errors.Count == 0, string.Join(" || ", errors));
    }
}
