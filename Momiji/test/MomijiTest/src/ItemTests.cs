using Momiji.Potions;

namespace MomijiTest;

/// <summary>Chaque relique (obtenue seule, combat neuf) et chaque potion (par la file d'actions).</summary>
public static class ItemTests
{
    private static Creature Foe => Bench.Enemies[0];
    private static Creature Other => Bench.Enemies[1];

    public static async Task Run()
    {
        await Bench.StartRun();
        Report.TakeErrors();
        await Relic<WatchBell>(() =>
        {
            Report.Equal("Watch Bell: 4 cards drawn Spotted", 4, SpottedInHand());
            RelicModel? better = ((BaseLib.Abstracts.CustomRelicModel)Bench.Me.Relics.First(r => r is WatchBell)).GetUpgradeReplacement();
            Report.Check("Watch Bell upgrades to Great Watch Bell", better is GreatWatchBell);
            return Task.CompletedTask;
        });
        await Relic<GreatWatchBell>(async () =>
        {
            Report.Equal("Great Watch Bell: turn 1", 4, SpottedInHand());
            await Bench.EndTurn();
            Report.Equal("Great Watch Bell: turn 2", 4, SpottedInHand());
            await Bench.EndTurn();
            await Bench.EndTurn();
            Report.Equal("Great Watch Bell: nothing on turn 4", 0, SpottedInHand());
        });
        await Relic<HoundsCollar>(() =>
        {
            Report.Check("Hound's Collar: 3 Scent to all", Bench.Enemies.All(e => Bench.Amount<ScentPower>(e) == 3));
            return Task.CompletedTask;
        });
        await Relic<SteelGauntlet>(() =>
        {
            Report.Equal("Steel Gauntlet: Block", 4, Bench.Hero.Block);
            Report.Equal("Steel Gauntlet: Riposte", 4, Bench.Amount<RipostePower>(Bench.Hero));
            return Task.CompletedTask;
        });
        await Relic<TravelShogi>(() =>
        {
            Report.Equal("Travel Shogi: one Pawn in hand", 1, PileType.Hand.GetPile(Bench.Me).Cards.Count(c => c is Pawn));
            return Task.CompletedTask;
        });
        await Relic<LacqueredBuckler>(async () =>
        {
            await Bench.Clear();
            await CreatureCmd.GainBlock(Bench.Hero, 100m, ValueProp.Unpowered, null);
            await Bench.Power<RipostePower>(Bench.Hero, 3);
            await MechanicsTests.Attack(Foe, 5);
            await MechanicsTests.Attack(Foe, 5);
            Report.Equal("Lacquered Buckler: 6 Block once", 96, Bench.Hero.Block);
        });
        await Relic<CrystalLens>(async () =>
        {
            await Bench.Clear();
            await MechanicsTests.FillDraw(8);
            Bench.Selector.Next = (_, _, _) => [];
            Report.Equal("Crystal Lens: Scout 3 shows 5", 5, (await ScoutCmd.Scout(Bench.Ctx, Bench.Me, 3)).Count);
        });
        CardModel deckRook = Bench.Run.CreateCard<Rook>(Bench.Me);
        await CardPileCmd.Add(deckRook, PileType.Deck);
        await Relic<ShogiTreatise>(() =>
        {
            Report.Check("Shogi Treatise: the Rook starts the combat promoted",
                Bench.Me.PlayerCombatState!.AllCards.Any(c => c is DragonKing) && !Bench.Me.PlayerCombatState.AllCards.Any(c => c is Rook));
            return Task.CompletedTask;
        });
        await CardPileCmd.RemoveFromDeck(deckRook, showPreview: false);
        await Relic<LookoutsCloak>(async () =>
        {
            await Bench.Clear();
            await MechanicsTests.FillDraw(6);
            await ScoutAll(3);
            await CardPileCmd.Draw(Bench.Ctx, 3m, Bench.Me);
            Report.Equal("Lookout's Cloak: 4 Block once", 4, Bench.Hero.Block);
        });

        foreach (RelicModel relic in Bench.Me.Relics.ToList())
        {
            await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(relic);
        }
        await Potion<HuntersMusk>(Foe, () =>
        {
            Report.Equal("Hunter's Musk: 8 Scent", 8, Bench.Amount<ScentPower>(Foe));
            Report.Equal("Hunter's Musk: other enemy untouched", 0, Bench.Amount<ScentPower>(Other));
        });
        await Potion<ClearsightDrops>(null, () => Report.Check("Clearsight Drops: used on empty piles without error", true));
        await Potion<PromotionSake>(null, () => Report.Check("Promotion Sake: both forms in hand, free",
            PileType.Hand.GetPile(Bench.Me).Cards.Count(c => c is DragonKing or DragonHorse && c.EnergyCost.GetAmountToSpend() == 0) == 2));
    }

    private static int SpottedInHand() => ScoutCmd.SpottedInHand(Bench.Me);

    private static async Task ScoutAll(int count)
    {
        Bench.Selector.Next = (_, _, _) => [];
        await ScoutCmd.Scout(Bench.Ctx, Bench.Me, count);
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
