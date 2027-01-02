namespace SeijaTest;

/// <summary>Chaque relique (obtenue seule, combat neuf) et chaque potion (par la file d'actions).</summary>
public static class ItemTests
{
    public static async Task Run()
    {
        await Bench.StartRun();
        Report.TakeErrors();
        await Relic<SeijaCrackedMirror>(async () =>
        {
            int first = Bench.Pile(PileType.Hand);
            await Bench.EndTurn();
            Report.Equal("Cracked Mirror: turn 2 draws one more", first + 1, Bench.Pile(PileType.Hand));
            await Bench.EndTurn();
            Report.Equal("Cracked Mirror: turn 3 does not", first, Bench.Pile(PileType.Hand));
        });
        await Relic<SeijaFlawlessMirror>(async () =>
        {
            int first = Bench.Pile(PileType.Hand);
            for (int turn = 2; turn <= 3; turn++)
            {
                await Bench.EndTurn();
                Report.Equal($"Flawless Mirror: turn {turn}", first + 1, Bench.Pile(PileType.Hand));
            }
        });
        await Relic<SeijaUpsideDownSandals>(async () =>
        {
            Report.Check("Sandals: Reversed on turn 1", Sense.IsReversed(Bench.Me));
            Report.Equal("Sandals: starting Reversed is not a flip", 0, Sense.FlipsThisTurn(Bench.Me));
            await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("Sandals: the first real flip", (false, 1), (Sense.IsReversed(Bench.Me), Sense.FlipsThisTurn(Bench.Me)));
        });
        await Relic<SeijaMalletReplica>(async () =>
        {
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("Mallet: 4 Block once", 4, Bench.Hero.Block);
        });
        await Relic<SeijaWantedPoster>(async () =>
        {
            int energy = Bench.Me.PlayerCombatState!.Energy;
            for (int i = 0; i < 6; i++) await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("Poster: energy on the sixth flip", energy + 1, Bench.Me.PlayerCombatState.Energy);
        });
        await Relic<SeijaPaperCrown>(async () =>
        {
            SeijaPaperCrown crown = Bench.Me.Relics.OfType<SeijaPaperCrown>().First();
            await crown.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
            Report.Equal("Paper Crown: still turn", 4, Bench.Hero.Block);
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await crown.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
            Report.Equal("Paper Crown: after a flip", 4, Bench.Hero.Block);
        });
        await Relic<SeijaStolenDrum>(() =>
        {
            Creature strongest = Bench.Enemies.MaxBy(e => e.CurrentHp)!;
            Report.Equal("Stolen Drum: the strongest only", (2, 2), (Bench.Amount<VulnerablePower>(strongest), Bench.Enemies.Sum(Bench.Amount<VulnerablePower>)));
            return Task.CompletedTask;
        });
        await Relic<SeijaTwoSidedSeal>(() =>
        {
            Report.Equal("Two-Sided Seal", 1, Bench.Amount<SeijaDoubleAgentPower>(Bench.Hero));
            return Task.CompletedTask;
        });
        await Relic<SeijaFalseBottom>(() =>
        {
            Report.Equal("False Bottom: two more cards", 7, Bench.Pile(PileType.Hand));
            return Task.CompletedTask;
        });
        await Relic<SeijaCrackedMirror>(async () =>
        {
            await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain<MegaCrit.Sts2.Core.Models.Relics.TouchOfOrobas>(Bench.Me);
            Report.Check("Touch of Orobas makes it flawless", Bench.Me.Relics.Any(r => r is SeijaFlawlessMirror), string.Join(", ", Bench.Me.Relics.Select(r => r.Id.Entry)));
        });

        foreach (RelicModel relic in Bench.Me.Relics.ToList())
        {
            await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(relic);
        }
        await Potion<SeijaUpsideDownBottle>(Bench.Hero, () => Report.Check("Upside-Down Bottle: Flips", Sense.IsReversed(Bench.Me)));
        await Potion<SeijaDuplicitySerum>(null, () => Report.Equal("Duplicity Serum", 2, Bench.Amount<SeijaDoubleAgentPower>(Bench.Hero)));
        await Potion<SeijaInversionElixir>(Bench.Hero, () => Report.Check("Inversion Elixir: used on an empty hand", true));
    }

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
            Bench.Selector.Next = (_, _, _) => [];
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
