using Doremi.Potions;

namespace DoremiTest;

/// <summary>Chaque relique (obtenue seule, combat neuf) et chaque potion (par la file d'actions).</summary>
public static class ItemTests
{
    private static Creature Foe => Bench.Enemies[0];
    private static Creature Other => Bench.Enemies[1];

    public static async Task Run()
    {
        await Bench.StartRun();
        Report.TakeErrors();
        await Relic<Nightcap>(() =>
        {
            Report.Equal("Nightcap: 3 sheep in total", 3, SheepEverywhere());
            RelicModel? better = ((BaseLib.Abstracts.CustomRelicModel)Bench.Me.Relics.First(r => r is Nightcap)).GetUpgradeReplacement();
            Report.Check("Nightcap upgrades to Ruler's Nightcap", better is RulersNightcap);
            return Task.CompletedTask;
        });
        await Relic<RulersNightcap>(() =>
        {
            Report.Equal("Ruler's Nightcap: 4 sheep in total", 4, SheepEverywhere());
            Report.Check("all upgraded", AllCombatCards().Where(c => c is Sheep).All(c => c.IsUpgraded));
            return Task.CompletedTask;
        });
        await Relic<WoolSocks>(async () =>
        {
            await Bench.Clear();
            await Bench.Play(await Bench.Give<Sheep>(PileType.Hand));
            Report.Equal("Wool Socks: first sheep 4 + 4", 8, Bench.Doremy.Block);
            await Bench.Play(await Bench.Give<Sheep>(PileType.Hand));
            Report.Equal("Wool Socks: second sheep 4", 12, Bench.Doremy.Block);
            await Bench.EndTurn();
            int block = Bench.Doremy.Block;
            await Bench.Play(await Bench.Give<Sheep>(PileType.Hand));
            Report.Equal("Wool Socks: works again next turn", block + 8, Bench.Doremy.Block);
        });
        await Relic<FeatherPillow>(() =>
        {
            Report.Check("Feather Pillow: 4 Drowsy to all", Bench.Enemies.All(e => Bench.Amount<DrowsyPower>(e) == 4));
            return Task.CompletedTask;
        });
        await Relic<DreamJar>(async () =>
        {
            await Bench.Clear();
            for (int i = 0; i < 5; i++)
            {
                await Bench.Give<StrikeDoremi>(PileType.Draw);
            }
            await Bench.Give<StrikeDoremi>(DreamPile.Dream);
            await Bench.Give<StrikeDoremi>(DreamPile.Dream);
            await Bench.Play(await Bench.Give<Digestion>(PileType.Hand, upgraded: true));
            Report.Equal("Dream Jar: draws 1 for the first Devoured card only", 1, Bench.Pile(PileType.Hand));
        });
        await Relic<OldAlarmClock>(async () =>
        {
            await Bench.Clear();
            await SleepCmd.DozeOff(Bench.Ctx, Foe, Bench.Doremy, null);
            await SleepCmd.WakeUp(Bench.Ctx, Foe);
            Report.Equal("Old Alarm Clock: 5 HP on wake", 5, Bench.Lost(Foe));
        });
        await Relic<BakuTail>(async () =>
        {
            await Bench.Clear();
            for (int i = 0; i < 3; i++)
            {
                await Bench.Give<StrikeDoremi>(DreamPile.Dream);
            }
            await Bench.EndTurn();
            Report.Equal("Baku Tail: 2 awaken", 1, DreamCmd.Count(Bench.Me));
        });
        await Relic<NightmareLantern>(async () =>
        {
            await Bench.Clear();
            await Bench.Power<NightTerrorPower>(Foe, 9);
            await SleepCmd.DozeOff(Bench.Ctx, Foe, Bench.Doremy, null);
            await SleepCmd.WakeUp(Bench.Ctx, Foe);
            Report.Equal("Nightmare Lantern: 9 Terror deals 13", 13, Bench.Lost(Foe));
            Report.Equal("Nightmare Lantern: halves to 4", 4, Bench.Amount<NightTerrorPower>(Foe));
        });
        await Relic<UltramarineElixir>(async () =>
        {
            await Bench.Clear();
            await Bench.Play(await Bench.Give<Lullaby>(PileType.Hand));
            Report.Check("Ultramarine Elixir: Lullaby applies 6 to all", Bench.Enemies.All(e => Bench.Amount<DrowsyPower>(e) == 6));
        });

        foreach (RelicModel relic in Bench.Me.Relics.ToList())
        {
            await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(relic);
        }
        await Potion<SleepingDraught>(Foe, () =>
        {
            Report.Check("Sleeping Draught: target Dozing, none left", SleepCmd.IsDozing(Foe) && Bench.Amount<DrowsyPower>(Foe) == 0);
            Report.Check("Sleeping Draught: other enemy untouched", !SleepCmd.IsDozing(Other));
        });
        await Potion<WarmMilk>(null, () => Report.Equal("Warm Milk: 3 upgraded sheep in hand", 3,
            PileType.Hand.GetPile(Bench.Me).Cards.Count(c => c is Sheep && c.IsUpgraded)));
        await Potion<BottledNightmare>(null, () => Report.Check("Bottled Nightmare: 15 Night Terror to all",
            Bench.Enemies.All(e => Bench.Amount<NightTerrorPower>(e) == 15)));
    }

    private static IEnumerable<CardModel> AllCombatCards() => Bench.Me.PlayerCombatState!.AllCards.Concat(DreamCmd.Cards(Bench.Me)).Distinct();
    private static int SheepEverywhere() => AllCombatCards().Count(c => c is Sheep);

    private static async Task Relic<T>(Func<Task> body) where T : RelicModel
    {
        string name = "relic " + typeof(T).Name;
        try
        {
            foreach (RelicModel relic in Bench.Me.Relics.ToList())
            {
                await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(relic);
            }
            await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain<T>(Bench.Me);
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

    private static async Task Potion<T>(Creature? target, Action check) where T : PotionModel
    {
        string name = "potion " + typeof(T).Name;
        try
        {
            await Bench.Clear();
            PotionModel potion = ModelDb.Potion<T>().ToMutable();
            await MegaCrit.Sts2.Core.Commands.PotionCmd.TryToProcure(potion, Bench.Me);
            potion.EnqueueManualUse(target);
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
