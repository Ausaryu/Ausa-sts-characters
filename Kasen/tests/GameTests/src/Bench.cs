using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;

namespace KasenTest;

/// <summary>Sélection automatique : prend le maximum de cartes dans l'ordre, sauf consigne contraire.</summary>
public sealed class Selector : ICardSelector
{
    public Func<List<CardModel>, int, int, IEnumerable<CardModel>>? Next;
    public int Calls;

    public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect)
    {
        Calls++;
        List<CardModel> list = options.ToList();
        IEnumerable<CardModel> picked = Next?.Invoke(list, minSelect, maxSelect) ?? list.Take(maxSelect);
        return Task.FromResult<IEnumerable<CardModel>>(picked.ToList());
    }

    public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) =>
        new() { card = options.FirstOrDefault()?.Card };
}

/// <summary>Outils communs : lancer une partie, préparer un combat, jouer une carte par le chemin normal du jeu.</summary>
public static class Bench
{
    public const int Hp = 5000;
    public static readonly Selector Selector = new();

    public static RunState Run => RunManager.Instance.DebugOnlyGetState()!;
    public static Player Me => Run.Players[0];
    public static Creature Hero => Me.Creature;
    public static ICombatState Combat => Hero.CombatState!;
    public static List<Creature> Enemies => Combat.HittableEnemies.ToList();
    public static PlayerChoiceContext Ctx => new BlockingPlayerChoiceContext();

    public static async Task WaitUntil(Func<bool> done, double seconds, string what)
    {
        DateTime limit = DateTime.UtcNow.AddSeconds(seconds);
        while (!done())
        {
            if (DateTime.UtcNow > limit)
            {
                throw new TimeoutException($"timeout ({seconds}s): {what}");
            }
            await Task.Delay(5);
        }
    }

    public static async Task StartRun(string seed = "KASENTEST")
    {
        SaveManager.Instance.SetFtuesEnabled(enabled: false);
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Instant;
        // Tout est débloqué : sans cela un profil neuf commence sans Neow.
        Player player = Player.CreateForNewRun(ModelDb.Character<KasenCharacter>(), UnlockState.all, 1uL);
        await NGame.Instance!.StartNewSingleplayerRun(player, shouldSave: false, ActModel.GetDefaultList(), Array.Empty<ModifierModel>(), seed, GameMode.Standard, isCustomGame: false)
            .WaitAsync(TimeSpan.FromSeconds(60));
        CardSelectorStack.SetTestSelector(Selector);
        Report.Info($"run started after {Report.Elapsed:0.0}s, character {Me.Character.Id}");
    }

    /// <summary>Remplace les animaux et le bras bandé du joueur par ceux-ci, au niveau 1.</summary>
    public static async Task Bonds(params KasenBond[] bonds)
    {
        foreach (KasenBond bond in Me.Relics.OfType<KasenBond>().ToList())
        {
            await RelicCmd.Remove(bond);
        }
        foreach (KasenBond bond in bonds)
        {
            await RelicCmd.Obtain(bond.ToMutable(), Me);
        }
    }

    public static async Task Fight()
    {
        EncounterModel encounter = ModelDb.Encounter<NibbitsNormal>().ToMutable();
        encounter.DebugSetRng(1);
        await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Unassigned, encounter, showTransition: false).WaitAsync(TimeSpan.FromSeconds(30));
        await WaitUntil(() => CombatManager.Instance.IsInProgress && Me.PlayerCombatState?.Phase == PlayerTurnPhase.Play, 30, "combat start");
        await Settle();
    }

    /// <summary>Attend que la file d'actions soit vide.</summary>
    public static async Task Settle(double seconds = 15)
    {
        await WaitUntil(() => RunManager.Instance.ActionQueueSet.IsEmpty && !RunManager.Instance.ActionExecutor.IsRunning, seconds, "action queue empty");
        await NGame.Instance!.AwaitProcessFrame();
    }

    /// <summary>Remet le combat à zéro : ni pouvoir, ni armure, ni carte.</summary>
    public static async Task Clear(int energy = 10)
    {
        Selector.Next = null;
        Selector.Calls = 0;
        CombatManager.Instance.History.Clear();
        await CardPileCmd.RemoveFromCombat(Me.PlayerCombatState!.AllCards.ToList());
        foreach (Creature creature in Enemies.Append(Hero))
        {
            foreach (PowerModel power in creature.Powers.ToList())
            {
                await PowerCmd.Remove(power);
            }
            await CreatureCmd.SetMaxAndCurrentHp(creature, Hp);
            creature.LoseBlockInternal(creature.Block);
        }
        await PlayerCmd.SetEnergy(energy, Me);
    }

    public static async Task<T> Give<T>(PileType pile, bool upgraded = false) where T : CardModel => (T)await Give(ModelDb.Card<T>(), pile, upgraded);

    public static async Task<CardModel> Give(CardModel canonical, PileType pile, bool upgraded = false)
    {
        CardModel card = Combat.CreateCard(canonical, Me);
        if (upgraded)
        {
            CardCmd.Upgrade(card);
        }
        await CardPileCmd.Add(card, pile);
        return card;
    }

    /// <summary>Joue une carte de la main comme le ferait un joueur (coût compris). Faux si le jeu la refuse.</summary>
    public static async Task<bool> Play(CardModel card, Creature? target = null)
    {
        target ??= card.TargetType == TargetType.AnyEnemy ? Enemies[0] : null;
        if (!card.TryManualPlay(target))
        {
            return false;
        }
        await Settle();
        return true;
    }

    /// <summary>Capture d'écran, si le jeu a un rendu (faux avec --headless).</summary>
    public static async Task<bool> Shot(string name)
    {
        var shot = await MegaCrit.Sts2.Core.Debug.ViewportCapture.GrabAsync();
        if (shot.Image == null)
        {
            Report.Info($"no screenshot {name}: {shot.Detail}");
            return false;
        }
        string path = Path.Combine(Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("KASEN_TEST_OUT")!)!, name + ".png");
        shot.Image.SavePng(path);
        Report.Info($"screenshot {path}");
        return true;
    }

    public static async Task EndTurn()
    {
        int turn = Me.PlayerCombatState!.TurnNumber;
        PlayerCmd.EndTurn(Me, canBackOut: false);
        await WaitUntil(() => Me.PlayerCombatState?.TurnNumber > turn && Me.PlayerCombatState.Phase == PlayerTurnPhase.Play, 30, "next player turn");
        await Settle();
    }

    public static int Amount<T>(Creature creature) where T : PowerModel => creature.GetPowerAmount<T>();
    public static int Pile(PileType pile) => pile.GetPile(Me).Cards.Count;
    public static int Lost(Creature creature) => Hp - creature.CurrentHp;
    public static Task Power<T>(Creature creature, decimal amount, Creature? applier = null) where T : PowerModel =>
        PowerCmd.Apply<T>(Ctx, creature, amount, applier ?? Hero, null);
}
