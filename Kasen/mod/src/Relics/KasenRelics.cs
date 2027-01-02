using System.Runtime.CompilerServices;
using KasenIbaraki.Cards;
using KasenIbaraki.Rules;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace KasenIbaraki.Relics;

public abstract class KasenRelic(RelicRarity rarity, Term terms = Term.None) : RelicModel
{
    public override RelicRarity Rarity => rarity;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Terms.HoverTips(terms);

    public virtual Task OnVowKept(PlayerChoiceContext context) => Task.CompletedTask;

    public virtual Task OnLapse(PlayerChoiceContext context) => Task.CompletedTask;

    protected bool IsFirstTurnOf(Player player) => player == Owner && player.PlayerCombatState?.TurnNumber == 1;
}

/// <summary>
/// Starter relic: once per act, adopt an animal, improve one, or strengthen the arm. Offered when the act starts, or before the next
/// room if the game was closed in between.
/// </summary>
public abstract class KasenFlute() : KasenRelic(RelicRarity.Starter, Term.Order)
{
    /// <summary>Kept by player: the sync which starts a multiplayer fight replaces the relics, this one included.</summary>
    private static readonly ConditionalWeakTable<Player, Question> s_questions = [];

    private int _actsAnswered;

    public static IEnumerable<KasenAnimal> Animals =>
        [ModelDb.Relic<KasenTiger>(), ModelDb.Relic<KasenEagle>(), ModelDb.Relic<KasenRaiju>(), ModelDb.Relic<KasenYoungDragon>()];

    [SavedProperty]
    public int KasenActsAnswered
    {
        get => _actsAnswered;
        set
        {
            AssertMutable();
            _actsAnswered = value;
        }
    }

    public override Task AfterActEntered() => OfferOncePerAct();

    public override Task BeforeRoomEntered(AbstractRoom room) => room is CombatRoom ? OfferBeforeFight() : Task.CompletedTask;

    /// <summary>The game enters a room behind a black screen, which would hide the question and block every player.</summary>
    private async Task OfferBeforeFight()
    {
        NTransition transition = NGame.Instance!.Transition;
        bool isBlack = transition.InTransition;
        Task offer = OfferOncePerAct();
        if (offer.IsCompleted || !isBlack || !LocalContext.IsMe(Owner))
        {
            await offer;
            return;
        }

        await transition.RoomFadeIn();
        await offer;
        await transition.RoomFadeOut();
    }

    private async Task OfferOncePerAct()
    {
        Player player = Owner;
        int act = player.RunState.CurrentActIndex + 1;
        if (KasenActsAnswered >= act)
        {
            return;
        }

        // Asked once even when a fight starts before the answer: the other players get a single one. After a sync which was
        // older than the answer, the new flute applies it again instead of asking.
        if (!s_questions.TryGetValue(player, out Question? question) || question.Act != act
            || (question.Flute == this && question.Answer.IsCompletedSuccessfully))
        {
            Func<Task<RelicModel?>> ask = PrepareQuestion();
            question = new Question(act, this, ask, ask());
            s_questions.AddOrUpdate(player, question);
        }
        else if (question.Answer.IsCanceled)
        {
            question = question with { Answer = question.Ask() };
            s_questions.AddOrUpdate(player, question);
        }

        RelicModel? picked;
        try
        {
            picked = await question.Answer;
        }
        catch (OperationCanceledException)
        {
            return; // The game closed the screen, as it does when a fight starts: asked again before that fight.
        }

        await player.Relics.OfType<KasenFlute>().First().Apply(act, picked);
    }

    /// <summary>
    /// What asks the question, again if the screen was closed. In multiplayer the others wait for the number reserved here, while
    /// <see cref="RelicSelectCmd"/> would take a new one each time.
    /// </summary>
    private Func<Task<RelicModel?>> PrepareQuestion()
    {
        Player player = Owner;
        List<KasenBond> offers = Animals.Append<KasenBond>(ModelDb.Relic<KasenBandagedArm>())
            .Select(bond => Owned(bond) ?? (KasenBond)bond.ToMutable())
            .Where(bond => bond.KasenLevel < KasenBond.MaxLevel)
            .ToList();
        NetGameType game = RunManager.Instance.NetService.Type;
        if (game == NetGameType.Singleplayer)
        {
            return () => AboveMap(RelicSelectCmd.FromChooseARelicScreen(player, offers));
        }

        PlayerChoiceSynchronizer choices = RunManager.Instance.PlayerChoiceSynchronizer;
        uint id = choices.ReserveChoiceId(player);
        if (!LocalContext.IsMe(player) || game == NetGameType.Replay)
        {
            return async () => offers.ElementAtOrDefault((await choices.WaitForRemoteChoice(player, id)).AsIndex());
        }

        return async () =>
        {
            RelicModel? picked = (await AboveMap(NChooseARelicSelection.ShowScreen(offers)!.RelicsSelected())).FirstOrDefault();
            offers.ForEach(SaveManager.Instance.MarkRelicAsSeen);
            choices.SyncLocalChoice(player, id, PlayerChoiceResult.FromIndex(offers.FindIndex(offer => offer == picked)));
            return picked;
        };
    }

    /// <summary>From act 2, an act starts on the open map, and the game hides every choice screen while the map is open.</summary>
    private static async Task<T> AboveMap<T>(Task<T> answer)
    {
        NMapScreen map = NMapScreen.Instance!;
        if (!map.IsOpen)
        {
            return await answer;
        }

        map.Close(animateOut: false);
        T picked = await answer;
        map.Open();
        return picked;
    }

    private async Task Apply(int act, RelicModel? picked)
    {
        if (KasenActsAnswered >= act)
        {
            return;
        }

        KasenActsAnswered = act;
        if (picked is not KasenBond bond)
        {
            return;
        }

        Flash();
        if (Owned(bond) is { } owned)
        {
            owned.KasenLevel++;
            owned.Flash();
            return;
        }

        await RelicCmd.Obtain(bond.CanonicalInstance.ToMutable(), Owner);
    }

    private KasenBond? Owned(KasenBond bond) => Owner.Relics.OfType<KasenBond>().FirstOrDefault(owned => owned.Id == bond.Id);

    private sealed record Question(int Act, KasenFlute Flute, Func<Task<RelicModel?>> Ask, Task<RelicModel?> Answer);
}

public sealed class KasenHermitFlute : KasenFlute;

/// <summary>What Touch of Orobas makes of <see cref="KasenHermitFlute"/>.</summary>
public sealed class KasenCelestialFlute : KasenFlute
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenTirelessPower>(2)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsFirstTurnOf(player))
        {
            Flash();
            await PowerCmd.Apply<KasenTirelessPower>(
                choiceContext, Owner.Creature, DynamicVars["KasenTirelessPower"].BaseValue, Owner.Creature, null);
        }
    }

    /// <summary>The act in progress was already answered with the former flute.</summary>
    public override Task AfterObtained()
    {
        KasenActsAnswered = Owner.RunState.CurrentActIndex + 1;
        return Task.CompletedTask;
    }
}

public sealed class KasenRiceBall() : KasenRelic(RelicRarity.Common, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KasenTirelessPower>(1)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsFirstTurnOf(player))
        {
            Flash();
            await PowerCmd.Apply<KasenTirelessPower>(
                choiceContext, Owner.Creature, DynamicVars["KasenTirelessPower"].BaseValue, Owner.Creature, null);
        }
    }
}

public sealed class KasenSpareBandage() : KasenRelic(RelicRarity.Common, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Unpowered)];

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner.Creature) && Arm.HoldOf(Owner) is not null)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
        }
    }
}

public sealed class KasenStrawBell() : KasenRelic(RelicRarity.Uncommon, Term.Vow)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Unpowered)];

    public override async Task OnVowKept(PlayerChoiceContext context)
    {
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
    }
}

public sealed class KasenTrainingWeights() : KasenRelic(RelicRarity.Uncommon, Term.Hold)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Grip", 3)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        // The first of the strongest enemies, in their order, so that every client picks the same.
        if (IsFirstTurnOf(player) && Owner.Creature.CombatState!.HittableEnemies.MaxBy(enemy => enemy.CurrentHp) is { } strongest)
        {
            Flash();
            await Arm.Hold(choiceContext, Owner, strongest, DynamicVars["Grip"].IntValue, null);
        }
    }
}

public sealed class KasenMeasuringBox() : KasenRelic(RelicRarity.Rare, Term.Lapse)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(5)];

    public override async Task OnLapse(PlayerChoiceContext context)
    {
        Flash();
        await PowerCmd.Apply<VigorPower>(context, Owner.Creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, null);
    }
}

public sealed class KasenShedScale() : KasenRelic(RelicRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(1), new PowerVar<VulnerablePower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsFirstTurnOf(player))
        {
            return;
        }

        Flash();
        List<Creature> enemies = Owner.Creature.CombatState!.HittableEnemies.ToList();
        await PowerCmd.Apply<WeakPower>(choiceContext, enemies, DynamicVars.Weak.BaseValue, Owner.Creature, null);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, enemies, DynamicVars.Vulnerable.BaseValue, Owner.Creature, null);
    }
}

public sealed class KasenSweetsBag() : KasenRelic(RelicRarity.Shop, Term.Order)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Turns", 3)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && player.PlayerCombatState!.TurnNumber % DynamicVars["Turns"].IntValue == 0)
        {
            Flash();
            await Pack.Order(choiceContext, Owner, null);
        }
    }
}
