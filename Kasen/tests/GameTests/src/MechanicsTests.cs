using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.AutoSlay.Helpers;

namespace KasenTest;

/// <summary>Le bras, les animaux, les vœux et le choix du début d'acte, dans de vrais combats.</summary>
public static class MechanicsTests
{
    private static Creature Foe => Bench.Enemies[0];
    private static Creature Other => Bench.Enemies[1];

    public static async Task Run()
    {
        bool neowBehind = false;
        RelicChoice.WhileOpen = () =>
        {
            neowBehind = UiHelper.FindAll<NEventOptionButton>(NRun.Instance!).Count > 0;
            return Task.CompletedTask;
        };
        await Bench.StartRun();
        RelicChoice.WhileOpen = () => Task.CompletedTask;
        Report.Check("act 1: the choice opens over Neow's room", neowBehind);
        Report.Equal("act 1: four animals and the arm are offered", "KasenTiger, KasenEagle, KasenRaiju, KasenYoungDragon, KasenBandagedArm",
            string.Join(", ", RelicChoice.Offers.Single().Select(relic => relic.GetType().Name)));
        Report.Equal("act 1: the tiger was adopted", 1, Level<KasenTiger>());
        List<NEventOptionButton> options = UiHelper.FindAll<NEventOptionButton>(NRun.Instance!).Where(button => !button.Option.IsLocked).ToList();
        int relics = Bench.Me.Relics.Count;
        await UiHelper.Click(options[0]);
        await Task.Delay(1000);
        Report.Check("act 1: Neow still gives a blessing afterwards",
            Bench.Me.Relics.Count > relics || UiHelper.FindAll<NEventOptionButton>(NRun.Instance!).Count != options.Count,
            $"{relics} then {Bench.Me.Relics.Count} relics");

        await ActChoices();
        await Bench.Fight();
        await ArmTests();
        await PackTests();
        await VowTests();
        await SyncDuringChoice();
    }

    /// <summary>La synchronisation d'avant-combat remplace les reliques. En dernier : l'écran du joueur local ne la suit pas.</summary>
    private static async Task SyncDuringChoice() =>
        await Test("a fight which starts during the choice asks nothing more", async () =>
        {
            Flute.KasenActsAnswered--;
            RelicChoice.Offers.Clear();
            int levels = Levels();
            SerializablePlayer beforeAnswer = Bench.Me.ToSerializable();
            Task first = Flute.AfterActEntered();
            Bench.Me.SyncWithSerializedPlayer(beforeAnswer);
            await Task.WhenAll(first, Flute.AfterActEntered());
            Report.Equal("one screen", 1, RelicChoice.Offers.Count);
            Report.Equal("one level", levels + 1, Levels());

            Bench.Me.SyncWithSerializedPlayer(beforeAnswer);
            await Flute.AfterActEntered();
            Report.Equal("still one screen", 1, RelicChoice.Offers.Count);
            Report.Equal("the answer is not lost", levels + 1, Levels());

            static int Levels() => Bench.Me.Relics.OfType<KasenBond>().Sum(bond => bond.KasenLevel);
        });

    private static async Task ActChoices()
    {
        await Test("the choice is made once per act", async () =>
        {
            RelicChoice.Offers.Clear();
            await Bench.Fight();
            Report.Equal("not offered again in act 1", 0, RelicChoice.Offers.Count);
        });
        await Test("an unanswered choice comes back before the next fight", async () =>
        {
            Flute.KasenActsAnswered = 0;
            RelicChoice.Offers.Clear();
            await Bench.Fight();
            Report.Equal("offered", 1, RelicChoice.Offers.Count);
            Report.Equal("the tiger improved", 2, Level<KasenTiger>());
        });
        await Test("save and reload", () =>
        {
            Player copy = Player.FromSerializable(Bench.Me.ToSerializable());
            KasenTiger tiger = copy.Relics.OfType<KasenTiger>().Single();
            Report.Equal("level kept", 2, tiger.KasenLevel);
            Report.Equal("text of the level", 11, tiger.DynamicVars["Effect"].IntValue);
            Report.Equal("act answered", 1, copy.Relics.OfType<KasenFlute>().Single().KasenActsAnswered);
            return Task.CompletedTask;
        });
        await Test("skipping gives nothing and is not asked again", async () =>
        {
            Flute.KasenActsAnswered = 0;
            RelicChoice.Next = _ => -1;
            await Bench.Fight();
            Report.Equal("the tiger stays", 2, Level<KasenTiger>());
            Report.Equal("answered", 1, Flute.KasenActsAnswered);
        });
        await Test("act 2 offers again, then a full animal is no longer offered", async () =>
        {
            RelicChoice.Next = _ => 0;
            RelicChoice.Offers.Clear();
            await RunManager.Instance.EnterAct(1).WaitAsync(TimeSpan.FromSeconds(30));
            Report.Equal("offered", 1, RelicChoice.Offers.Count);
            Report.Equal("level 3", 3, Level<KasenTiger>());
            Report.Check("the map is open again", NMapScreen.Instance!.IsOpen);
            Flute.KasenActsAnswered = 1;
            await Bench.Fight();
            Report.Check("no tiger any more", RelicChoice.Offers.Last().All(relic => relic is not KasenTiger));
            Report.Equal("the eagle instead", 1, Level<KasenEagle>());
        });
        await Test("the choice before a fight shows through the fade to black", async () =>
        {
            FastModeType speed = SaveManager.Instance.PrefsSave.FastMode;
            SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
            Flute.KasenActsAnswered = 1;
            RelicChoice.Offers.Clear();
            await RunManager.Instance.FadeOut();
            await Bench.Fight();
            Report.Equal("offered", 1, RelicChoice.Offers.Count);
            Report.Equal("answered", 2, Flute.KasenActsAnswered);
            SaveManager.Instance.PrefsSave.FastMode = speed;
        });
        await Test("two hooks at once open one screen", async () =>
        {
            Flute.KasenActsAnswered = 1;
            RelicChoice.Offers.Clear();
            await Task.WhenAll(Flute.AfterActEntered(), Flute.AfterActEntered());
            Report.Equal("one screen", 1, RelicChoice.Offers.Count);
        });
        await Test("a screen closed without an answer comes back", async () =>
        {
            Flute.KasenActsAnswered = 1;
            RelicChoice.Offers.Clear();
            RelicChoice.WhileOpen = async () =>
            {
                NOverlayStack.Instance!.Clear();
                await Task.Delay(300); // Le jeu ne retire l'écran qu'à l'image suivante.
            };
            await Flute.AfterActEntered();
            Report.Equal("not answered", 1, Flute.KasenActsAnswered);
            RelicChoice.WhileOpen = () => Task.CompletedTask;
            await Task.Delay(300); // L'écran est encore en train de quitter l'arbre.
            await Flute.AfterActEntered();
            Report.Equal("asked again", 2, RelicChoice.Offers.Count);
            Report.Equal("answered", 2, Flute.KasenActsAnswered);
        });
        await Test("Touch of Orobas", async () =>
        {
            RelicChoice.Offers.Clear();
            await RelicCmd.Obtain<TouchOfOrobas>(Bench.Me);
            Report.Check("celestial flute", Flute is KasenCelestialFlute, string.Join(", ", Bench.Me.Relics.Select(relic => relic.Id.Entry)));
            await Bench.Fight();
            Report.Equal("not offered twice in the same act", 0, RelicChoice.Offers.Count);
            Report.Equal("2 Tireless", 2, Bench.Amount<KasenTirelessPower>(Bench.Hero));
            await RunManager.Instance.EnterAct(2).WaitAsync(TimeSpan.FromSeconds(30));
            Report.Equal("offered in act 3", 1, RelicChoice.Offers.Count);
        });
    }

    private static async Task ArmTests()
    {
        await Test("the hold reduces one hit per turn", async () =>
        {
            await Bench.Power<KasenHoldPower>(Foe, 4);
            await HitHero(Foe);
            Report.Equal("first hit", 6, Bench.Lost(Bench.Hero));
            await HitHero(Foe);
            Report.Equal("second hit", 16, Bench.Lost(Bench.Hero));
            await HitHero(Other);
            Report.Equal("hit of another enemy", 26, Bench.Lost(Bench.Hero));
            await Bench.EndTurn();
            await CreatureCmd.SetCurrentHp(Bench.Hero, Bench.Hp);
            Bench.Hero.LoseBlockInternal(Bench.Hero.Block);
            int strength = Bench.Amount<StrengthPower>(Foe);
            await HitHero(Foe);
            Report.Equal("reduced again next turn", 6 + strength, Bench.Lost(Bench.Hero));
        });
        await Test("each debuff tightens, up to 10", async () =>
        {
            await Bench.Power<KasenHoldPower>(Foe, 8);
            await Bench.Power<WeakPower>(Foe, 1);
            Report.Equal("9", 9, Bench.Amount<KasenHoldPower>(Foe));
            await Bench.Power<VulnerablePower>(Foe, 2);
            await Bench.Power<WeakPower>(Foe, 1);
            Report.Equal("10 at most", 10, Bench.Amount<KasenHoldPower>(Foe));
        });
        await Test("a new prey keeps half of the Grip", async () =>
        {
            await Arm.Hold(Bench.Ctx, Bench.Me, Foe, 6, null);
            await Arm.Hold(Bench.Ctx, Bench.Me, Other, 2, null);
            Report.Equal("left", 0, Bench.Amount<KasenHoldPower>(Foe));
            Report.Equal("half and two", 5, Bench.Amount<KasenHoldPower>(Other));
        });
        await Test("Change Grip keeps all of it", async () =>
        {
            await Arm.Hold(Bench.Ctx, Bench.Me, Other, 6, null);
            await Bench.Play(await Bench.Give<KasenChangeGrip>(PileType.Hand), Foe);
            Report.Equal("all and one", (7, 0), (Bench.Amount<KasenHoldPower>(Foe), Bench.Amount<KasenHoldPower>(Other)));
        });
        await Test("Artifact does not take the arm away", async () =>
        {
            await Arm.Hold(Bench.Ctx, Bench.Me, Foe, 4, null);
            await Bench.Power<ArtifactPower>(Other, 2, Other);
            await Arm.Hold(Bench.Ctx, Bench.Me, Other, 2, null);
            Report.Equal("still on the first enemy", (4, 0), (Bench.Amount<KasenHoldPower>(Foe), Bench.Amount<KasenHoldPower>(Other)));
        });
        await Test("the bandaged arm", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenBandagedArm>());
            Bench.Me.Relics.OfType<KasenBandagedArm>().Single().KasenLevel = 2;
            await Arm.Hold(Bench.Ctx, Bench.Me, Foe, 2, null);
            Report.Equal("2 more Grip", 4, Bench.Amount<KasenHoldPower>(Foe));
            await PlayNew<KasenHeel>();
            Report.Equal("an Order without animal: 5 + 2 per level", 9, Bench.Lost(Foe));
            await Arm.Recall(Bench.Ctx, Bench.Me, null);
            Report.Equal("Recall: 5 per Grip", 29, Bench.Lost(Foe));
        });
        await Test("Lone Arm", async () =>
        {
            await Bench.Bonds();
            await PlayNew<KasenLoneArm>();
            await Bench.Power<KasenHoldPower>(Foe, 4);
            await PlayNew<StrikeKasen>();
            Report.Equal("full Strike", 6, Bench.Lost(Foe));
            await Arm.Recall(Bench.Ctx, Bench.Me, null);
            Report.Equal("4 per Grip", 22, Bench.Lost(Foe));
        });
        await Test("Hundred Hands", async () =>
        {
            await PlayNew<KasenHundredHands>();
            await Bench.Power<VulnerablePower>(Foe, 5);
            await Bench.EndTurn();
            Report.Equal("only the enemy with a debuff", (6, 0), (Bench.Lost(Foe), Bench.Lost(Other)));
        });
    }

    private static async Task PackTests()
    {
        await Test("the chosen animal acts, and no card is left behind", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenTiger>(), ModelDb.Relic<KasenEagle>());
            Bench.Selector.Next = (cards, _, _) => [cards.Single(card => card is KasenEagleChoice)];
            await PlayNew<KasenHeel>();
            Report.Equal("the eagle", (0, 6), (Bench.Lost(Foe), Bench.Hero.Block));
            Report.Check("no choice card in the fight", Bench.Me.PlayerCombatState!.AllCards.All(card => card is not AnimalChoice));
            await PlayNew<KasenHeel>();
            Report.Equal("then the tiger, without a choice", (7, 1), (Bench.Lost(Foe), Bench.Selector.Calls));
            await PlayNew<KasenHeel>();
            Report.Equal("nobody is left", (7, 6), (Bench.Lost(Foe), Bench.Hero.Block));
            await Bench.EndTurn();
            Report.Equal("rested next turn", 2, Pack.Ready(Bench.Me).Count);
        });
        await Test("Tireless", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenTiger>());
            await PlayNew<KasenTraining>();
            for (int i = 0; i < 4; i++) await PlayNew<KasenHeel>();
            Report.Equal("2 free Orders, a third, then none", 21, Bench.Lost(Foe));
        });
        await Test("the tiger follows the arm", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenTiger>());
            await Bench.Power<KasenHoldPower>(Other, 3);
            await PlayNew<KasenHeel>();
            Report.Equal("the prey", (0, 7), (Bench.Lost(Foe), Bench.Lost(Other)));
        });
        await Test("raiju and young dragon", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenRaiju>(), ModelDb.Relic<KasenYoungDragon>());
            await PlayNew<KasenCrossedAttack>();
            Report.Equal("everyone, then the debuffs", (4, 4, 1, 1),
                (Bench.Lost(Foe), Bench.Lost(Other), Bench.Amount<WeakPower>(Foe), Bench.Amount<VulnerablePower>(Foe)));
        });
        await Test("Absolute Trust and Hunting Instinct", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenTiger>());
            await PlayNew<KasenAbsoluteTrust>();
            await PlayNew<KasenHuntingInstinct>();
            await PlayNew<KasenHeel>();
            Report.Equal("11 and 3", 14, Bench.Lost(Foe));
        });
        await Test("The Fourth Place", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenTiger>());
            int relics = Bench.Me.Relics.Count;
            await PlayNew<KasenFourthPlace>(upgraded: true);
            await PlayNew<KasenCrossedAttack>();
            Report.Equal("the tiger and an eagle of level 2", (7, 9), (Bench.Lost(Foe), Bench.Hero.Block));
            Report.Equal("no relic added", relics, Bench.Me.Relics.Count);
            await Bench.EndTurn();
            Report.Equal("the guest rests too", 2, Pack.Ready(Bench.Me).Count);
        });
        await Test("Queen of the Mountain", async () =>
        {
            await PlayNew<KasenMountainQueen>();
            await Bench.EndTurn();
            Report.Equal("1 Tireless", 1, Bench.Amount<KasenTirelessPower>(Bench.Hero));
        });
        await Test("Lightning Storm", async () =>
        {
            await Bench.Bonds(ModelDb.Relic<KasenEagle>(), ModelDb.Relic<KasenYoungDragon>());
            await PlayNew<KasenLightningStorm>();
            Pack.Of(Bench.Me).ToList().ForEach(animal => animal.IsTired = true);
            await Bench.EndTurn();
            Report.Equal("3 per tired animal", 6, Bench.Lost(Other));
        });
    }

    private static async Task VowTests()
    {
        await Test("Patience kept", async () =>
        {
            await PlayNew<KasenVowPatience>();
            await PlayNew<DefendKasen>();
            for (int i = 0; i < 10; i++) await Bench.Give<DefendKasen>(PileType.Draw);
            await Bench.EndTurn();
            Report.Equal("one more card", 6, Bench.Pile(PileType.Hand));
            Report.Equal("1 Tireless", 1, Bench.Amount<KasenTirelessPower>(Bench.Hero));
            Report.Check("the Vow is over", Vows.Current(Bench.Me) is null);
            await PlayNew<KasenLevitation>();
            Report.Equal("Levitation sees it", 13, Bench.Hero.Block);
        });
        await Test("Patience broken by an Attack", async () =>
        {
            await PlayNew<KasenOniNature>();
            await PlayNew<KasenVowPatience>();
            await PlayNew<StrikeKasen>();
            Report.Check("broken", Vows.Current(Bench.Me) is null);
            Report.Equal("a Lapse", 1, Bench.Amount<StrengthPower>(Bench.Hero));
            await Bench.EndTurn();
            Report.Equal("no Tireless", 0, Bench.Amount<KasenTirelessPower>(Bench.Hero));
        });
        await Test("the cards played before count", async () =>
        {
            await PlayNew<StrikeKasen>();
            await PlayNew<KasenVowPatience>();
            Report.Check("broken at once", Vows.Current(Bench.Me) is null);
        });
        await Test("Silence allows three cards", async () =>
        {
            await PlayNew<KasenVowSilence>();
            for (int i = 0; i < 3; i++) await PlayNew<DefendKasen>();
            Report.Check("kept after three", Vows.Current(Bench.Me) is KasenVowSilencePower);
            await PlayNew<DefendKasen>();
            Report.Check("broken by the fourth", Vows.Current(Bench.Me) is null);
        });
        await Test("Restraint allows one Attack", async () =>
        {
            await PlayNew<KasenVowRestraint>();
            await PlayNew<StrikeKasen>();
            Report.Check("kept after one", Vows.Current(Bench.Me) is KasenVowRestraintPower);
            await Bench.EndTurn();
            Report.Equal("Vigor", 8, Bench.Amount<VigorPower>(Bench.Hero));
        });
        await Test("the Palm is an Attack which forbids Skills", async () =>
        {
            await PlayNew<KasenVowPalm>();
            await PlayNew<StrikeKasen>();
            await Bench.EndTurn();
            Report.Equal("9 to everyone", (24, 9), (Bench.Lost(Foe), Bench.Lost(Other)));
            await PlayNew<KasenVowPalm>();
            await PlayNew<DefendKasen>();
            Report.Check("broken by a Skill", Vows.Current(Bench.Me) is null);
        });
        await Test("Fasting looks at the energy of the end of the turn", async () =>
        {
            await PlayNew<KasenVowFasting>();
            await Bench.EndTurn();
            Report.Equal("kept: one more energy", 4, Bench.Me.PlayerCombatState!.Energy);
            await PlayNew<KasenVowFasting>();
            await PlayerCmd.SetEnergy(0, Bench.Me);
            await Bench.EndTurn();
            Report.Equal("not kept", 3, Bench.Me.PlayerCombatState.Energy);
        });
        await Test("a second Vow breaks the first", async () =>
        {
            await PlayNew<KasenOniNature>();
            await PlayNew<KasenVowSilence>();
            await PlayNew<KasenVowFasting>();
            Report.Check("the new one stays", Vows.Current(Bench.Me) is KasenVowFastingPower);
            Report.Equal("a Lapse", 1, Bench.Amount<StrengthPower>(Bench.Hero));
        });
        await Test("the powers of kept Vows", async () =>
        {
            await PlayNew<KasenThousandDays>();
            await PlayNew<KasenSageBody>();
            await PlayNew<KasenEternalVow>();
            await PlayNew<KasenVowFasting>();
            await Bench.EndTurn();
            Report.Equal("Strength, Dexterity and two more energy", (1, 1, 5),
                (Bench.Amount<StrengthPower>(Bench.Hero), Bench.Amount<DexterityPower>(Bench.Hero), Bench.Me.PlayerCombatState!.Energy));
        });
    }

    private static KasenFlute Flute => Bench.Me.Relics.OfType<KasenFlute>().Single();

    private static int Level<T>() where T : KasenBond => Bench.Me.Relics.OfType<T>().SingleOrDefault()?.KasenLevel ?? 0;

    private static Task HitHero(Creature enemy) => CreatureCmd.Damage(Bench.Ctx, [Bench.Hero], 10, ValueProp.Move, enemy);

    private static async Task PlayNew<T>(bool upgraded = false) where T : CardModel
    {
        CardModel card = await Bench.Give<T>(PileType.Hand, upgraded);
        Report.Check($"{typeof(T).Name} played", await Bench.Play(card));
    }

    private static async Task Test(string name, Func<Task> body)
    {
        Report.Info(name);
        try
        {
            if (CombatManager.Instance.IsInProgress)
            {
                await Bench.Clear();
            }
            await body().WaitAsync(TimeSpan.FromSeconds(60));
        }
        catch (Exception e)
        {
            Report.Check(name, false, e.ToString());
        }
        List<string> errors = Report.TakeErrors();
        Report.Check(name + ": no error logged", errors.Count == 0, string.Join(" || ", errors));
    }
}
