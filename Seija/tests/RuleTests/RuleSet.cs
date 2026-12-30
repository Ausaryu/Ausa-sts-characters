using static RuleTests.Suite;

namespace RuleTests;

/// <summary>La règle des deux faces, et ce qui s'y accroche.</summary>
internal static class RuleSet
{
    public static void Register()
    {
        Test("rule: Upright first, then each play turns over", async () =>
        {
            Fight f = new();
            Equal(false, f.Reversed, "sense at the start");
            await f.Play<SeijaReverseNeedle>();
            Equal(6, f.Hurt(), "Upright damage");
            Equal(true, f.Reversed, "sense after one play");
            await f.Play<SeijaReverseNeedle>();
            Equal(16, f.Hurt(), "then Reversed damage");
            Equal(false, f.Reversed, "sense after two plays");
        });
        Test("rule: a replay reads the new sense", async () =>
        {
            Fight f = new();
            await f.Play(f.Give<SeijaReverseNeedle>(), plays: 2);
            Equal(16, f.Hurt(), "6 then 10");
            Equal(false, f.Reversed, "sense");
        });
        Test("rule: other cards ignore the sense", async () =>
        {
            Fight f = new();
            await f.Play<StrikeSeija>();
            await f.Play<DefendSeija>();
            Equal((6, 5, false, 0), (f.Hurt(), f.Block, f.Reversed, Sense.FlipsThisTurn(f.Me)), "damage, Block, sense, flips");
        });
        Test("rule: the sense lasts between turns, the count does not", async () =>
        {
            Fight f = new();
            await f.Play<SeijaElusiveCloth>();
            Equal(1, Sense.FlipsThisTurn(f.Me), "flips");
            await f.NextTurn();
            Equal((true, 0), (f.Reversed, Sense.FlipsThisTurn(f.Me)), "sense and flips on the next turn");
        });
        Test("rule: two Seijas are independent", async () =>
        {
            Fight f = new(players: 2);
            await f.Play<SeijaReverseNeedle>();
            Equal((true, false), (f.Reversed, Sense.IsReversed(f.Players[1])), "senses");
            await f.Play(f.Give<SeijaReverseNeedle>(owner: f.Players[1]));
            Equal(12, f.Hurt(), "both Upright");
        });
        Test("rule: showing a card changes nothing", () =>
        {
            Fight f = new();
            SeijaReverseNeedle card = f.Give<SeijaReverseNeedle>();
            for (int i = 0; i < 3; i++) Equal(6m, card.DynamicVars.CalculatedDamage.Calculate(f.Enemy), "preview");
            Equal(false, f.Reversed, "sense");
            Equal(6m, ModelDb.Card<SeijaReverseNeedle>().DynamicVars.CalculatedDamage.Calculate(null), "outside a run");
            return Task.CompletedTask;
        });
        Test("rule: the hand is redrawn at each flip", async () =>
        {
            Fight f = new();
            int before = PileType.Hand.GetPile(f.Me).Redraws;
            await f.Flip();
            Equal(before + 1, PileType.Hand.GetPile(f.Me).Redraws, "redraws");
        });
        Test("rule: setting the sense it has is no flip", async () =>
        {
            Fight f = new();
            await f.Play<SeijaRiftUmbrella>();
            await f.Play<SeijaRiftUmbrella>();
            Equal((true, 1), (f.Reversed, Sense.FlipsThisTurn(f.Me)), "sense and flips");
        });
        Test("rule: nothing flips once the combat is over", async () =>
        {
            Fight f = new(hp: 5);
            await f.Play<SeijaReverseNeedle>();
            Equal((false, 0), (f.Reversed, Sense.FlipsThisTurn(f.Me)), "sense and flips");
        });
        Test("Strength, Weak and Dexterity apply to the active face", async () =>
        {
            Fight f = new();
            await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(), f.Me.Creature, 2, null, null);
            await PowerCmd.Apply<DexterityPower>(new BlockingPlayerChoiceContext(), f.Me.Creature, 2, null, null);
            await f.Play<SeijaReverseNeedle>();
            Equal(8, f.Hurt(), "damage");
            await f.Play<SeijaElusiveCloth>();
            Equal(11, f.Block, "Block");
        });
        Test("Wrong Way Up: only that card, until the end of combat", async () =>
        {
            Fight f = new();
            f.Give<StrikeSeija>();
            SeijaReverseNeedle needle = f.Give<SeijaReverseNeedle>();
            await f.Play<SeijaWrongWayLabel>();
            Equal((true, false), (needle.IsContrary, f.Reversed), "card and player");
            await f.Play(needle);
            Equal(10, f.Hurt(), "first play");
            await f.Play(needle);
            Equal(16, f.Hurt(), "second play");
            Equal(true, ((TwoFacedCard)needle.CreateClone()).IsContrary, "a copy keeps it");
            Equal(false, f.Give<SeijaReverseNeedle>().IsContrary, "another needle");
        });
        Test("Two Faces: both faces of the first two-faced card, one flip", async () =>
        {
            Fight f = new();
            await f.Play<SeijaTwoFaces>();
            await f.Play<SeijaReverseNeedle>();
            Equal((16, true, 1), (f.Hurt(), f.Reversed, Sense.FlipsThisTurn(f.Me)), "damage, sense, flips");
            await f.Play<SeijaReverseNeedle>();
            Equal(26, f.Hurt(), "the second card applies one face");
            await f.NextTurn(energy: 100);
            await f.Play<SeijaReverseNeedle>();
            Equal(42, f.Hurt(), "again on the next turn");
        });
        Test("Two Faces: the enemy killed by the first face", async () =>
        {
            Fight f = new(enemies: 2, hp: 6);
            await f.Play<SeijaTwoFaces>();
            await f.Play<SeijaEvilInTheMirror>();
            Equal((12, true), (f.Block, f.Reversed), "Block and sense");
        });
        Test("Amanojaku and Contradiction", async () =>
        {
            Fight f = new();
            await f.Play<SeijaAmanojaku>();
            await f.Play<SeijaContradiction>();
            await f.Flip();
            Equal(3, f.Hurt(), "damage of the flip");
            await f.EndTurn();
            Equal((7, 0), (f.Hurt(), f.Block), "end of turn Reversed");
            await f.Flip();
            await f.EndTurn();
            Equal((10, 4), (f.Hurt(), f.Block), "end of turn Upright");
        });
        Test("Rebellion: third flip of each turn", async () =>
        {
            Fight f = new();
            for (int i = 0; i < 5; i++) f.Give<StrikeSeija>(pile: PileType.Draw);
            await f.Play<SeijaRebellion>();
            f.Energy = 0;
            foreach ((int energy, int hand) in new[] { (0, 0), (0, 0), (1, 1), (1, 1) })
            {
                await f.Flip();
                Equal((energy, hand), (f.Energy, PileType.Hand.GetPile(f.Me).Cards.Count), "energy and hand");
            }
        });
        Test("Gensokyo Overturned: first flip of each turn", async () =>
        {
            Fight f = new();
            await f.Play<SeijaGensokyoOverturned>();
            await f.Flip();
            await f.Flip();
            Equal((1, 1), (f.Me.Creature.GetPowerAmount<StrengthPower>(), f.Me.Creature.GetPowerAmount<DexterityPower>()), "after two flips");
            await f.NextTurn();
            await f.Flip();
            Equal(2, f.Me.Creature.GetPowerAmount<StrengthPower>(), "next turn");
        });
        Test("relics: mirrors", async () =>
        {
            foreach ((bool flawless, int[] hands) in new[] { (false, new[] { 5, 6, 5, 5 }), (true, [5, 6, 6, 6]) })
            {
                Fight f = new();
                for (int i = 0; i < 12; i++) f.Give<StrikeSeija>(pile: PileType.Draw);
                if (flawless) f.Relic<SeijaFlawlessMirror>(); else f.Relic<SeijaCrackedMirror>();
                await f.StartTurn(5);
                foreach (int hand in hands)
                {
                    Equal(hand, PileType.Hand.GetPile(f.Me).Cards.Count, $"hand of turn {f.Me.PlayerCombatState!.TurnNumber}");
                    await f.NextTurn(5);
                }
            }
        });
        Test("relics: sandals, mallet, poster", async () =>
        {
            Fight f = new();
            f.Relic<SeijaUpsideDownSandals>();
            f.Relic<SeijaMalletReplica>();
            SeijaWantedPoster poster = f.Relic<SeijaWantedPoster>();
            await f.StartTurn();
            Equal((true, 4), (f.Reversed, f.Block), "sense and Block of turn 1");
            for (int i = 0; i < 4; i++) await f.Flip();
            Equal((5, 3, 4), (poster.DisplayAmount, f.Energy, f.Block), "before the sixth flip");
            await f.Flip();
            Equal((0, 4), (poster.DisplayAmount, f.Energy), "sixth flip");
            await f.NextTurn();
            Equal(false, f.Reversed, "the sandals act once");
        });
        Test("potion", async () =>
        {
            Fight f = new();
            for (int i = 0; i < 3; i++) f.Give<StrikeSeija>(pile: PileType.Draw);
            await f.Drink<SeijaUpsideDownBottle>();
            Equal((2, true), (PileType.Hand.GetPile(f.Me).Cards.Count, f.Reversed), "hand and sense");
        });
        Test("fuzz: random combats", Fuzz);
    }

    /// <summary>Des parties au hasard avec toutes les cartes : rien ne casse, et le sens suit exactement les bascules.</summary>
    private static async Task Fuzz()
    {
        CardModel[] pool = ModelDb.CardPool<SeijaKijin.SeijaCardPool>().AllCards.ToArray();
        for (int seed = 0; seed < 2000; seed++)
        {
            Random random = new(seed);
            Fight f = new(random.Next(1, 4), random.Next(1, 3), 120, seed);
            CardSelectCmd.Choose = (options, count) => options.OrderBy(_ => random.Next()).Take(random.Next(count + 1)).ToList();
            foreach (Player player in f.Players)
            {
                for (int i = 0; i < 20; i++) f.Give(pool[random.Next(pool.Length)], random.Next(2) == 0, PileType.Draw, player);
            }

            f.Relic<SeijaCrackedMirror>();
            f.Relic<SeijaMalletReplica>();
            f.Relic<SeijaWantedPoster>();
            await f.StartTurn(5);
            for (int turn = 0; turn < 12 && !CombatManager.Instance.IsOverOrEnding; turn++)
            {
                bool before = f.Reversed;
                for (int played = 0; played < 60 && !CombatManager.Instance.IsOverOrEnding; played++)
                {
                    CardModel[] playable = f.Players.SelectMany(p => PileType.Hand.GetPile(p).Cards
                        .Where(c => c.EnergyCost.GetWithModifiers(CostModifiers.All) <= p.PlayerCombatState!.Energy)).ToArray();
                    if (playable.Length == 0) break;
                    await f.Play(playable[random.Next(playable.Length)], plays: random.Next(8) == 0 ? 2 : 1);
                    Equal(before ^ Sense.FlipsThisTurn(f.Me) % 2 == 1, f.Reversed, $"sense, seed {seed}");
                    if (f.Players.Any(p => p.PlayerCombatState!.Energy < 0)) throw new Exception($"negative energy, seed {seed}");
                }

                await f.NextTurn(5);
            }
        }
    }
}
