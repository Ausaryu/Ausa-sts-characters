using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Settings;

namespace SeijaTest;

/// <summary>La règle des deux faces et les cartes qui la détournent, dans de vrais combats.</summary>
public static class MechanicsTests
{
    private static Creature Foe => Bench.Enemies[0];
    private static bool Reversed => Sense.IsReversed(Bench.Me);

    public static async Task Run()
    {
        await Bench.StartRun();
        await Bench.Fight();
        await Test("two faces in turn", async () =>
        {
            await PlayNew<SeijaReverseNeedle>();
            Report.Equal("Upright damage", 6, Bench.Lost(Foe));
            Report.Check("Reversed after it", Reversed);
            await PlayNew<SeijaReverseNeedle>();
            Report.Equal("then Reversed damage", 15, Bench.Lost(Foe));
            Report.Check("Upright again", !Reversed);
        });
        await Test("a replay applies the other face", async () =>
        {
            SeijaReverseNeedle card = await Bench.Give<SeijaReverseNeedle>(PileType.Hand);
            card.BaseReplayCount = 1;
            Report.Check("played", await Bench.Play(card));
            Report.Equal("6 then 9", 15, Bench.Lost(Foe));
            Report.Equal("flips", 2, Sense.FlipsThisTurn(Bench.Me));
        });
        await Test("the text follows the side and Strength", async () =>
        {
            SeijaReverseNeedle card = await Bench.Give<SeijaReverseNeedle>(PileType.Hand);
            await Bench.Power<StrengthPower>(Bench.Hero, 2);
            Text("Upright", card, "8");
            await Sense.Flip(Bench.Ctx, Bench.Me);
            Text("Reversed", card, "11");
        });
        await Test("the side lasts between turns", async () =>
        {
            await PlayNew<SeijaElusiveCloth>();
            await Bench.EndTurn();
            Report.Check("still Reversed", Reversed);
            Report.Equal("no flip counted", 0, Sense.FlipsThisTurn(Bench.Me));
        });
        await Test("Two Faces", async () =>
        {
            await PlayNew<SeijaTwoFaces>();
            await PlayNew<SeijaReverseNeedle>();
            Report.Equal("both faces", 15, Bench.Lost(Foe));
            await PlayNew<SeijaReverseNeedle>();
            Report.Equal("only once a turn", 24, Bench.Lost(Foe));
        });
        await Test("Swap Ranks", async () =>
        {
            CardModel strike = await Bench.Give<StrikeSeija>(PileType.Hand), bow = await Bench.Give<SeijaDreamBow>(PileType.Hand);
            await PlayNew<SeijaSwapRanks>();
            Report.Equal("costs", (2, 1), (strike.EnergyCost.GetAmountToSpend(), bow.EnergyCost.GetAmountToSpend()));
            await Bench.Play(strike);
            Report.Equal("back once played", 1, strike.EnergyCost.GetAmountToSpend());
        });
        await Test("Overturn Everything is cheaper after flips", async () =>
        {
            CardModel card = await Bench.Give<SeijaOverturnEverything>(PileType.Hand);
            Report.Equal("before", 3, card.EnergyCost.GetAmountToSpend());
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("after two flips", 1, card.EnergyCost.GetAmountToSpend());
        });
        await Test("Contradiction and Amanojaku", async () =>
        {
            await PlayNew<SeijaContradiction>();
            await PlayNew<SeijaAmanojaku>();
            await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("Amanojaku", 4, Bench.Enemies.Sum(Bench.Lost));
            int enemies = Bench.Enemies.Count;
            await Bench.EndTurn();
            Report.Equal("Contradiction, Reversed", 4 + 4 * enemies, Bench.Enemies.Sum(Bench.Lost));
        });
        await Test("Wrong Way Up, through the real hand selection", async () =>
        {
            await Bench.Give<StrikeSeija>(PileType.Hand);
            SeijaReverseNeedle needle = await Bench.Give<SeijaReverseNeedle>(PileType.Hand);
            await Bench.Give<SeijaElusiveCloth>(PileType.Hand);
            SeijaWrongWayLabel label = await Bench.Give<SeijaWrongWayLabel>(PileType.Hand);
            await Bench.Settle();
            using IDisposable real = CardSelectorStack.SuspendTestSelector();
            SaveManager.Instance.PrefsSave.FastMode = FastModeType.Fast;
            try
            {
                Report.Check("played", label.TryManualPlay(null));
                var hand = NCombatRoom.Instance!.Ui.Hand;
                await Bench.WaitUntil(() => hand.IsInCardSelection, 10, "hand selection opens");
                await Task.Delay(300);
                NHandCardHolder holder = UiHelper.FindAll<NHandCardHolder>(hand).First(h => h.CardNode?.Model == needle);
                holder.EmitSignal(NCardHolder.SignalName.Pressed, holder);
                await Task.Delay(300);
                if (UiHelper.FindAll<NConfirmButton>(hand).FirstOrDefault(b => b.IsEnabled) is { } confirm)
                {
                    await UiHelper.Click(confirm);
                }

                await Bench.Settle();
            }
            finally
            {
                SaveManager.Instance.PrefsSave.FastMode = FastModeType.Instant;
            }

            Report.Check("the needle is contrary", needle.IsContrary);
            await Bench.Play(needle);
            Report.Equal("Reversed face while Upright", 9, Bench.Lost(Foe));
        });
        await Test("Inside Out swaps the piles", async () =>
        {
            for (int i = 0; i < 3; i++) await Bench.Give<StrikeSeija>(PileType.Draw);
            for (int i = 0; i < 5; i++) await Bench.Give<DefendSeija>(PileType.Discard);
            await PlayNew<SeijaInsideOut>();
            Report.Equal("draw, discard, hand", (3, 3, 2), (Bench.Pile(PileType.Draw), Bench.Pile(PileType.Discard), Bench.Pile(PileType.Hand)));
            Report.Check("Defends drawn", Hand().All(c => c is DefendSeija));
        });
        await Test("the bottom of the draw pile", async () =>
        {
            await Bench.Give<StrikeSeija>(PileType.Draw);
            await Bench.Give<SeijaDreamBow>(PileType.Draw);
            await PlayNew<SeijaBottomsUp>();
            Report.Check("Bottoms Up", PileType.Draw.GetPile(Bench.Me).Cards[0] is SeijaDreamBow);
            await PlayNew<SeijaDregs>();
            Report.Equal("Dregs, the third after a shuffle", 3, Bench.Pile(PileType.Hand));
            await Bench.Clear();
            await Bench.Give<StrikeSeija>(PileType.Discard);
            await PlayNew<SeijaDregs>();
            Report.Equal("Dregs shuffles, then stops", 1, Bench.Pile(PileType.Hand));
            await Bench.Clear();
            for (int i = 0; i < 10; i++) await Bench.Give<DefendSeija>(PileType.Hand);
            await Bench.Give<StrikeSeija>(PileType.Draw);
            await CardPileCmd.RemoveFromCombat(Hand()[0]);
            await PlayNew<SeijaPettyTheft>();
            Report.Equal("Petty Theft fills the hand", 10, Bench.Pile(PileType.Hand));
            await CardPileCmd.RemoveFromCombat(Hand()[0]);
            await Bench.Give<StrikeSeija>(PileType.Draw);
            await Bench.Give<StrikeSeija>(PileType.Draw);
            await PlayNew<SeijaDregs>();
            Report.Equal("no more than 10 cards", 10, Bench.Pile(PileType.Hand));
        });
        await Test("Read Backwards", async () =>
        {
            await Bench.Give<DefendSeija>(PileType.Draw);
            await Bench.Give<SeijaReverseNeedle>(PileType.Draw);
            await PlayNew<SeijaReadBackwards>();
            Report.Equal("the needle was played", 6, Bench.Enemies.Sum(Bench.Lost));
            Report.Check("and flipped", Reversed);
        });
        await Test("Blame Shift", async () =>
        {
            await Bench.Power<WeakPower>(Bench.Hero, 2);
            await Bench.Power<VulnerablePower>(Bench.Hero, 3);
            await Bench.Power<FrailPower>(Bench.Hero, 1);
            await PlayNew<SeijaBlameShift>();
            Report.Equal("mine", (0, 0, 0), (Bench.Amount<WeakPower>(Bench.Hero), Bench.Amount<VulnerablePower>(Bench.Hero), Bench.Amount<FrailPower>(Bench.Hero)));
            Report.Equal("theirs", (2, 3, 1), (Bench.Amount<WeakPower>(Foe), Bench.Amount<VulnerablePower>(Foe), Bench.Amount<FrailPower>(Foe)));
            Report.Equal("Block without Frail", 8, Bench.Hero.Block);
        });
        await Test("Steal the Crown", async () =>
        {
            await Bench.Power<StrengthPower>(Foe, 3);
            await PlayNew<SeijaStealTheCrown>();
            Report.Equal("Strength", (1, 2), (Bench.Amount<StrengthPower>(Foe), Bench.Amount<StrengthPower>(Bench.Hero)));
            await Bench.Power<ArtifactPower>(Foe, 1);
            await PlayNew<SeijaStealTheCrown>();
            Report.Equal("Artifact keeps it", (1, 2), (Bench.Amount<StrengthPower>(Foe), Bench.Amount<StrengthPower>(Bench.Hero)));
        });
        await Test("Level Down", async () =>
        {
            CardModel strike = await Bench.Give<StrikeSeija>(PileType.Hand), bow = await Bench.Give<SeijaDreamBow>(PileType.Hand);
            await PlayNew<SeijaLevelDown>();
            Report.Equal("costs", (1, 1), (strike.EnergyCost.GetAmountToSpend(), bow.EnergyCost.GetAmountToSpend()));
            await PlayNew<SeijaLevelDown>();
            Report.Equal("nothing left to lower", 1, bow.EnergyCost.GetAmountToSpend());
        });
        await Test("Spinning Top", async () =>
        {
            await PlayerCmd.SetEnergy(3, Bench.Me);
            await PlayNew<SeijaSpinningTop>();
            Report.Equal("damage, flips, energy", (24, 3, 0), (Bench.Lost(Foe), Sense.FlipsThisTurn(Bench.Me), Bench.Me.PlayerCombatState!.Energy));
            await PlayNew<SeijaSpinningTop>();
            Report.Equal("X = 0", 24, Bench.Lost(Foe));
        });
        await Test("Status Quo, Pendulum and Law of the Small", async () =>
        {
            for (int i = 0; i < 3; i++) await Bench.Give<StrikeSeija>(PileType.Draw);
            await PlayNew<SeijaPendulum>();
            await PlayNew<SeijaLawOfTheSmall>();
            Report.Equal("the power itself was paid", 0, Bench.Hero.Block);
            await PlayNew<SeijaStuckOutTongue>();
            await PlayNew<StrikeSeija>();
            Report.Equal("Block for the free card only", 3, Bench.Hero.Block);
            Report.Equal("no draw on the first flip", 0, Bench.Pile(PileType.Hand));
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("one draw on the second", 1, Bench.Pile(PileType.Hand));
        });
        await Test("Status Quo waits for a still turn", async () =>
        {
            SeijaStatusQuoPower power = (await PowerCmd.Apply<SeijaStatusQuoPower>(Bench.Ctx, Bench.Hero, 5m, Bench.Hero, null))!;
            await power.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
            Report.Equal("still", 5, Bench.Hero.Block);
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await power.BeforeSideTurnEnd(Bench.Ctx, CombatSide.Player, [Bench.Hero]);
            Report.Equal("after a flip", 5, Bench.Hero.Block);
        });
        await Test("Rebellion and Gensokyo Overturned", async () =>
        {
            for (int i = 0; i < 3; i++) await Bench.Give<StrikeSeija>(PileType.Draw);
            await PlayNew<SeijaRebellion>();
            await PlayNew<SeijaGensokyoOverturned>();
            int energy = Bench.Me.PlayerCombatState!.Energy;
            for (int i = 0; i < 4; i++) await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("energy and hand", (energy + 1, 1), (Bench.Me.PlayerCombatState.Energy, Bench.Pile(PileType.Hand)));
            Report.Equal("Strength and Dexterity", (1, 1), (Bench.Amount<StrengthPower>(Bench.Hero), Bench.Amount<DexterityPower>(Bench.Hero)));
        });
        await Test("Swap Ranks counts a discount of the card once", async () =>
        {
            await Sense.Flip(Bench.Ctx, Bench.Me);
            CardModel all = await Bench.Give<SeijaOverturnEverything>(PileType.Hand), strike = await Bench.Give<StrikeSeija>(PileType.Hand);
            await PlayNew<SeijaSwapRanks>();
            Report.Equal("costs", (0, 3), (all.EnergyCost.GetAmountToSpend(), strike.EnergyCost.GetAmountToSpend()));
        });
        await Test("setting the side it has is no flip", async () =>
        {
            await PlayNew<SeijaRiftUmbrella>();
            await PlayNew<SeijaRiftUmbrella>();
            Report.Equal("side and flips", (true, 1), (Reversed, Sense.FlipsThisTurn(Bench.Me)));
        });
        await Test("Rabble and Mallet Blow count the hand", async () =>
        {
            await Bench.Give<StrikeSeija>(PileType.Hand);
            await Bench.Give<SeijaStuckOutTongue>(PileType.Hand);
            await Bench.Give<SeijaDreamBow>(PileType.Hand);
            await Bench.Give<SeijaSpinningTop>(PileType.Hand);
            await PlayNew<SeijaRabble>();
            Report.Equal("Rabble: two cheap cards", 11, Bench.Lost(Foe));
            await PlayNew<SeijaMalletBlow>();
            Report.Equal("Mallet Blow: 1 + 0 + 2 energy", 11 + 20, Bench.Lost(Foe));
        });
        await Test("Boomerang and Undertow", async () =>
        {
            for (int i = 0; i < 3; i++) await Bench.Give<DefendSeija>(PileType.Draw);
            await PlayNew<SeijaBoomerang>();
            Report.Check("Boomerang on the bottom", PileType.Draw.GetPile(Bench.Me).Cards[^1] is SeijaBoomerang);
            await Bench.Give<StrikeSeija>(PileType.Draw);
            await PlayNew<SeijaUndertow>();
            Report.Equal("two attacks among four cards", 11 + 16, Bench.Lost(Foe));
            Report.Equal("draw and discard", (1, 5), (Bench.Pile(PileType.Draw), Bench.Pile(PileType.Discard)));
        });
        await Test("Long Grudge grows in a still hand", async () =>
        {
            SeijaLongGrudge card = await Bench.Give<SeijaLongGrudge>(PileType.Hand);
            await Bench.EndTurn();
            Report.Check("kept in hand", card.Pile?.Type == PileType.Hand);
            Report.Equal("after a still turn", 20, card.DynamicVars.Damage.IntValue);
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await Bench.EndTurn();
            Report.Equal("after a flip", 20, card.DynamicVars.Damage.IntValue);
        });
        await Test("Cornered Rat", async () =>
        {
            await Bench.Give<StrikeSeija>(PileType.Draw);
            await CreatureCmd.SetCurrentHp(Bench.Hero, Bench.Hp / 2);
            int energy = Bench.Me.PlayerCombatState!.Energy;
            await PlayNew<SeijaCorneredRat>();
            Report.Equal("energy, hand", (energy, 1), (Bench.Me.PlayerCombatState.Energy, Bench.Pile(PileType.Hand)));
        });
        await Test("Topsy-Turvy", async () =>
        {
            for (int i = 0; i < 4; i++) await Bench.Give<StrikeSeija>(PileType.Draw);
            for (int i = 0; i < 3; i++) await Bench.Give<DefendSeija>(PileType.Hand);
            await PlayNew<SeijaTopsyTurvy>();
            Report.Check("three Strikes instead", Hand().Count == 3 && Hand().All(c => c is StrikeSeija));
        });
        await Test("Double Agent, after Two Faces", async () =>
        {
            await PlayNew<SeijaTwoFaces>();
            await PlayNew<SeijaDoubleAgent>();
            await PlayNew<SeijaReverseNeedle>();
            Report.Equal("Two Faces first", (15, 1), (Bench.Lost(Foe), Bench.Amount<SeijaDoubleAgentPower>(Bench.Hero)));
            await PlayNew<SeijaReverseNeedle>();
            Report.Equal("then Double Agent", (30, 0), (Bench.Lost(Foe), Bench.Amount<SeijaDoubleAgentPower>(Bench.Hero)));
            await PlayNew<SeijaReverseNeedle>();
            Report.Equal("then one face", 36, Bench.Lost(Foe));
        });
        await Test("Mirror Image", async () =>
        {
            SeijaReverseNeedle needle = await Bench.Give<SeijaReverseNeedle>(PileType.Hand, true);
            await PlayNew<SeijaMirrorImage>();
            SeijaReverseNeedle? image = Hand().OfType<SeijaReverseNeedle>().FirstOrDefault(c => c != needle);
            Report.Check("an upgraded contrary copy", image is { IsContrary: true, IsUpgraded: true } && !needle.IsContrary);
        });
        await Test("Balance of Power and Tengu's Toy Camera", async () =>
        {
            await Bench.Power<StrengthPower>(Foe, 5);
            await Bench.Power<StrengthPower>(Bench.Hero, 1);
            await PlayNew<SeijaBalanceOfPower>();
            Report.Equal("swapped", (1, 5), (Bench.Amount<StrengthPower>(Foe), Bench.Amount<StrengthPower>(Bench.Hero)));
            await PlayNew<SeijaBalanceOfPower>();
            Report.Equal("no swap when stronger", (1, 5), (Bench.Amount<StrengthPower>(Foe), Bench.Amount<StrengthPower>(Bench.Hero)));
            await PlayNew<SeijaTenguCamera>();
            Report.Equal("photographed", (-6, -7), (Bench.Amount<StrengthPower>(Foe), Bench.Amount<StrengthPower>(Bench.Enemies[1])));
            await Bench.EndTurn();
            Report.Equal("camera gone next turn", 0, Bench.Enemies.Sum(Bench.Amount<SeijaTenguCameraPower>));
        });
        await Test("Turn Back Time and Spin Out", async () =>
        {
            await Bench.Give<StrikeSeija>(PileType.Discard);
            await Bench.Give<DefendSeija>(PileType.Discard);
            await Bench.Give<SeijaDreamBow>(PileType.Discard);
            await PlayNew<SeijaTurnBackTime>();
            Report.Check("the last two", Hand().Count == 2 && !Hand().Any(c => c is StrikeSeija));
            await PlayNew<SeijaSpinOut>();
            Report.Equal("two flips", 2, Sense.FlipsThisTurn(Bench.Me));
        });
        await Test("Inverse Economy", async () =>
        {
            CardModel[] cards = [await Bench.Give<SeijaStuckOutTongue>(PileType.Hand), await Bench.Give<StrikeSeija>(PileType.Hand),
                await Bench.Give<SeijaDreamBow>(PileType.Hand), await Bench.Give<SeijaTwoFaces>(PileType.Hand), await Bench.Give<SeijaSpinningTop>(PileType.Hand)];
            await PlayNew<SeijaInverseEconomy>();
            Report.Equal("costs", "3 2 1 0", string.Join(" ", cards.Take(4).Select(c => c.EnergyCost.GetAmountToSpend())));
            Report.Check("X stays X", cards[4].EnergyCost.CostsX);
        });
        await Test("Grand Reversal", async () =>
        {
            await Bench.Give<SeijaReverseNeedle>(PileType.Hand);
            await Bench.Give<StrikeSeija>(PileType.Hand);
            await Bench.Give<SeijaReverseNeedle>(PileType.Hand);
            await PlayNew<SeijaGrandReversal>();
            Report.Equal("both needles, one per face", 15, Bench.Enemies.Sum(Bench.Lost));
            Report.Equal("the Strike stays", 1, Bench.Pile(PileType.Hand));
        });
        await Test("Momentum and Spite", async () =>
        {
            await PlayNew<SeijaMomentum>();
            await PlayNew<SeijaSpite>();
            await Sense.Flip(Bench.Ctx, Bench.Me);
            Report.Equal("Reversed is no debuff", (2, 0), (Bench.Hero.Block, Bench.Lost(Foe)));
            await PlayNew<SeijaFalseSurrender>();
            Report.Equal("Weak is one", (6, 6), (Bench.Lost(Foe), Bench.Lost(Bench.Enemies[1])));
        });
        await Test("Stubbornness, Immovable, Hourglass, From Below", async () =>
        {
            for (int i = 0; i < 12; i++) await Bench.Give<StrikeSeija>(PileType.Draw);
            await PlayNew<SeijaStubbornness>();
            await PlayNew<SeijaImmovable>();
            await PlayNew<SeijaHourglass>();
            await PlayNew<SeijaFromBelow>();
            await Bench.EndTurn();
            Report.Equal("energy, Strength, hand, side", (4, 2, 6, true),
                (Bench.Me.PlayerCombatState!.Energy, Bench.Amount<StrengthPower>(Bench.Hero), Bench.Pile(PileType.Hand), Reversed));
            await Bench.EndTurn();
            Report.Equal("after the flip of the hourglass", (3, 2), (Bench.Me.PlayerCombatState!.Energy, Bench.Amount<StrengthPower>(Bench.Hero)));
        });
        await Test("Anarchy", async () =>
        {
            await PlayNew<SeijaAnarchy>();
            CardModel bow = await Bench.Give<SeijaDreamBow>(PileType.Hand);
            Report.Equal("not on the turn it is played", 2, bow.EnergyCost.GetAmountToSpend());
            await Bench.EndTurn();
            CardModel first = await Bench.Give<SeijaDreamBow>(PileType.Hand), second = await Bench.Give<SeijaDreamBow>(PileType.Hand);
            Report.Equal("first card free", 0, first.EnergyCost.GetAmountToSpend());
            await Bench.Play(first);
            Report.Equal("second card paid", 2, second.EnergyCost.GetAmountToSpend());
        });
        await Test("World in the Mirror", async () =>
        {
            await PlayNew<SeijaMirrorWorld>();
            await Bench.Power<WeakPower>(Bench.Hero, 2);
            await Bench.Power<VulnerablePower>(Bench.Hero, 2);
            await Bench.Power<FrailPower>(Bench.Hero, 2);
            await PlayNew<SeijaRecoil>();
            Report.Equal("17 + 25%", 21, Bench.Lost(Foe));
            await PlayNew<SeijaBottomsUp>();
            Report.Equal("8 + 25%", 10, Bench.Hero.Block);
            Bench.Hero.LoseBlockInternal(10);
            await CreatureCmd.Damage(Bench.Ctx, Bench.Hero, 20m, ValueProp.Move, Foe);
            Report.Equal("20 - 25%", 15, Bench.Lost(Bench.Hero));
        });
        await Test("Pecking Order", async () =>
        {
            await PlayNew<SeijaPeckingOrder>();
            await PlayNew<DefendSeija>();
            Report.Equal("same cost", 0, Bench.Enemies.Sum(Bench.Lost));
            await PlayNew<SeijaRiftUmbrella>();
            Report.Equal("lower cost", 6, Bench.Enemies.Sum(Bench.Lost));
            await PlayNew<SeijaDecoyDoll>();
            await PlayNew<DefendSeija>();
            Report.Equal("lower again", 12, Bench.Enemies.Sum(Bench.Lost));
        });
        await Test("Mirror Trap", async () =>
        {
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await PlayNew<SeijaMirrorTrap>();
            await CreatureCmd.Damage(Bench.Ctx, Bench.Hero, 4m, ValueProp.Move, Foe);
            Report.Equal("sent back", 4, Bench.Lost(Foe));
        });
        await Test("the description of each power on Seija", async () =>
        {
            foreach (Type type in typeof(SeijaMod).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(PowerModel).IsAssignableFrom(t)))
            {
                foreach (int amount in new[] { 1, 2 })
                {
                    PowerModel power = ModelDb.DebugPower(type).ToMutable();
                    await PowerCmd.Apply(Bench.Ctx, power, Bench.Hero, amount, Bench.Hero, null);
                    string text = string.Join(" / ", power.HoverTips.OfType<MegaCrit.Sts2.Core.HoverTips.HoverTip>().Take(1).Select(t => t.Description));
                    Report.Check($"{type.Name} {amount}", text != "" && !text.Contains('{') && !text.Contains('}'), text);
                    await PowerCmd.Remove(power);
                }
            }
        });
        await Test("a new combat starts Upright", async () =>
        {
            await Sense.Flip(Bench.Ctx, Bench.Me);
            await Bench.Fight();
            Report.Check("Upright", !Reversed);
        });
    }

    private static void Text(string side, CardModel card, string number)
    {
        card.DynamicVars.ClearPreview();
        card.UpdateDynamicVarPreview(CardPreviewMode.Normal, Foe, card.DynamicVars);
        string text = System.Text.RegularExpressions.Regex.Replace(card.GetDescriptionForPile(PileType.Hand, Foe), @"\[/?\w+(=[^\]]*)?\]", "");
        Report.Check($"{side} text shows {number}", text.Contains($"(Deals {number} damage)"), text);
    }

    private static IReadOnlyList<CardModel> Hand() => PileType.Hand.GetPile(Bench.Me).Cards;

    private static async Task PlayNew<T>() where T : CardModel
    {
        T card = await Bench.Give<T>(PileType.Hand);
        Report.Check($"{typeof(T).Name} played", await Bench.Play(card));
    }

    private static async Task Test(string name, Func<Task> body)
    {
        try
        {
            if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
            {
                await Bench.Fight();
            }

            await Bench.EndTurn();
            await Bench.Clear();
            Report.TakeErrors();
            Report.Info(name);
            await body().WaitAsync(TimeSpan.FromSeconds(60));
        }
        catch (Exception e)
        {
            Report.Check(name, false, "exception " + e);
        }

        List<string> errors = Report.TakeErrors();
        Report.Check($"{name}: no error logged", errors.Count == 0, string.Join(" || ", errors));
    }
}
