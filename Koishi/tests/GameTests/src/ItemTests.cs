namespace KoishiTest;

/// <summary>La relique de départ, avec le deck de départ.</summary>
public static class ItemTests
{
    public static async Task Run()
    {
        await Bench.StartRun();
        Report.Equal("starting deck", "DEFEND_KOISHI x3, KOISHI_IMPULSE x2, KOISHI_WANDERING x1, STRIKE_KOISHI x4",
            string.Join(", ", Bench.Me.Deck.Cards.GroupBy(c => c.Id.Entry).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} x{g.Count()}")));
        Report.Equal("HP", (70, 70), (Bench.Hero.CurrentHp, Bench.Hero.MaxHp));
        Report.Check("starting relic", Bench.Me.Relics.Single() is KoishiClosedThirdEye);
        Report.TakeErrors();
        for (int fight = 1; fight <= 3; fight++)
        {
            await Bench.Fight();
            Report.Equal($"fight {fight}: one more card on turn 1", 6, Bench.Pile(PileType.Hand));
            Report.Check($"fight {fight}: the first one is Unconscious", PileType.Hand.GetPile(Bench.Me).Cards[0] is UnconsciousCard);
            await Bench.EndTurn();
            Report.Equal($"fight {fight}: not on turn 2", 5, Bench.Pile(PileType.Hand));
        }

        foreach (CardModel card in Bench.Me.Deck.Cards.Where(c => c is UnconsciousCard).ToList())
        {
            await CardPileCmd.RemoveFromDeck(card);
        }
        await Bench.Fight();
        Report.Equal("no Unconscious card to find: nothing", 5, Bench.Pile(PileType.Hand));
        List<string> errors = Report.TakeErrors();
        Report.Check("no error logged", errors.Count == 0, string.Join(" || ", errors));
    }
}
