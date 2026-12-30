using MegaCrit.Sts2.Core.Runs;

namespace RuleTests;

/// <summary>Un combat de la maquette : les ennemis n'agissent pas d'eux-mêmes.</summary>
internal sealed class Fight : ICombatState, IRunState
{
    private static readonly PlayerChoiceContext s_context = new BlockingPlayerChoiceContext();

    public List<Creature> Enemies { get; } = [];
    public List<Player> Players { get; } = [];
    public RunRngSet Rng { get; }
    public IReadOnlyList<Creature> HittableEnemies => Enemies.Where(e => e.IsAlive).ToList();
    public Player Me => Players[0];
    public Creature Enemy => Enemies[0];
    public int Energy { get => Me.PlayerCombatState!.Energy; set => Me.PlayerCombatState!.Energy = value; }
    public int Block => Me.Creature.Block;
    public bool Reversed => Sense.IsReversed(Me);

    public Fight(int enemies = 1, int players = 1, int hp = 1000, int seed = 1)
    {
        Rng = new RunRngSet(seed);
        CombatManager.Instance.IsOverOrEnding = false;
        CardSelectCmd.Choose = (options, count) => options.Take(count).ToList();
        for (int i = 0; i < enemies; i++) Enemies.Add(new Creature { CurrentHp = hp, CombatState = this });
        for (int i = 0; i < players; i++)
        {
            Creature body = new() { CurrentHp = 72, CombatState = this };
            Player player = new() { Creature = body, Character = ModelDb.Character<Character>(), RunState = this };
            player.PlayerCombatState = new PlayerCombatState { TurnNumber = 1, Energy = 100 };
            body.Player = player;
            Players.Add(player);
        }
    }

    public int Hurt(int enemy = 0, int hp = 1000) => hp - Enemies[enemy].CurrentHp;

    public T Give<T>(bool upgraded = false, PileType pile = PileType.Hand, Player? owner = null) where T : CardModel =>
        (T)Give(ModelDb.Card<T>(), upgraded, pile, owner);

    public CardModel Give(CardModel canonical, bool upgraded = false, PileType pile = PileType.Hand, Player? owner = null)
    {
        CardModel card = (CardModel)canonical.ToMutableModel();
        card.Owner = owner ?? Me;
        if (upgraded) card.Upgrade();
        CardPileCmd.Move(card, pile);
        return card;
    }

    public T Relic<T>() where T : RelicModel
    {
        T relic = (T)ModelDb.Relic<T>().ToMutableModel();
        relic.Owner = Me;
        Me.List.Add(relic);
        return relic;
    }

    /// <summary>Joue la carte comme le jeu : coût, piles, puis autant de fois que demandé.</summary>
    public async Task Play(CardModel card, Creature? target = null, int plays = 1)
    {
        Player owner = card.Owner;
        owner.PlayerCombatState!.Energy -= card.EnergyCost.GetWithModifiers(CostModifiers.All);
        card.EnergyCost.Clear();
        CardPileCmd.Move(card, PileType.Play);
        target ??= card.TargetType == TargetType.AnyEnemy ? HittableEnemies.FirstOrDefault() : null;
        for (int i = 0; i < plays; i++)
        {
            CardPlay play = new() { Card = card, Target = target, PlayIndex = i, PlayCount = plays };
            await card.Play(s_context, play);
            foreach (AbstractModel model in Listeners(owner)) await model.AfterCardPlayed(s_context, play);
        }

        if (card.Type == CardType.Power) card.Pile!.List.Remove(card);
        else CardPileCmd.Move(card, card.Keywords.Contains(CardKeyword.Exhaust) ? PileType.Exhaust : PileType.Discard);
    }

    public async Task<T> Play<T>(bool upgraded = false, Creature? target = null) where T : CardModel
    {
        T card = Give<T>(upgraded);
        await Play(card, target);
        return card;
    }

    public Task Flip() => Sense.Flip(s_context, Me);

    public Task Drink<T>() where T : PotionModel => ((PotionModel)ModelDb.Potion<T>().ToMutableModel()).Use(s_context, Me.Creature);

    public async Task StartTurn(int draw = 0, int energy = 3)
    {
        foreach (Player player in Players)
        {
            player.PlayerCombatState!.Energy = energy;
            player.Creature.Block = 0;
            foreach (AbstractModel model in Listeners(player)) await model.BeforeHandDraw(player, s_context, this);
            await CardPileCmd.Draw(s_context, draw, player);
            foreach (AbstractModel model in Listeners(player)) await model.AfterPlayerTurnStart(s_context, player);
        }
    }

    public async Task EndTurn()
    {
        List<Creature> side = Players.Select(p => p.Creature).ToList();
        foreach (Player player in Players)
        {
            foreach (AbstractModel model in Listeners(player)) await model.BeforeSideTurnEnd(s_context, CombatSide.Player, side);
            foreach (CardModel card in player.Piles[PileType.Hand].Cards.ToList())
            {
                card.EnergyCost.Clear();
                if (!card.Keywords.Contains(CardKeyword.Retain)) CardPileCmd.Move(card, PileType.Discard);
            }
        }
    }

    public async Task NextTurn(int draw = 0, int energy = 3)
    {
        await EndTurn();
        foreach (Player player in Players) player.PlayerCombatState!.TurnNumber++;
        await StartTurn(draw, energy);
    }

    private static List<AbstractModel> Listeners(Player player) => [.. player.Creature.Powers, .. player.Relics];
}
