using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace MegaCrit.Sts2.Core.Entities.Cards
{
    public enum CardType { None, Attack, Skill, Power, Status, Curse }
    public enum CardRarity { None, Basic, Common, Uncommon, Rare, Ancient, Token }
    public enum TargetType { None, Self, AnyEnemy, AllEnemies, RandomEnemy, AnyPlayer, AnyAlly }
    public enum CardKeyword { None, Exhaust, Ethereal, Innate, Unplayable, Retain }
    public enum CardTag { None, Strike, Defend }
    public enum PileType { None, Draw, Hand, Discard, Exhaust, Play }
    public enum CostModifiers { None, Local, Global, All }

    public sealed class CardPlay
    {
        public required CardModel Card { get; init; }
        public required Creature? Target { get; init; }
        public int PlayIndex { get; init; }
        public int PlayCount { get; init; } = 1;
    }

    public sealed class CardPile(PileType type)
    {
        internal readonly List<CardModel> List = [];
        public PileType Type => type;
        public IReadOnlyList<CardModel> Cards => List;
        public int Redraws { get; private set; }
        public void InvokeContentsChanged() => Redraws++;
    }

    public static class PileTypeExtensions
    {
        public static CardPile GetPile(this PileType type, Player player) => player.Piles[type];
    }

    public sealed class CardEnergyCost(CardModel card, int canonical)
    {
        private int _base = canonical;
        private int? _set;

        public int Canonical => _base;
        public bool CostsX => false;
        public void UpgradeBy(int amount) => _base += amount;
        public void SetThisTurnOrUntilPlayed(int cost, bool reduceOnly = false) => _set = cost;
        internal void Clear() => _set = null;

        public int GetWithModifiers(CostModifiers modifiers)
        {
            decimal cost = _set ?? _base;
            if (modifiers == CostModifiers.All && card.TryModifyEnergyCostInCombat(card, cost, out decimal modified))
            {
                cost = modified;
            }

            return (int)cost;
        }
    }
}

namespace MegaCrit.Sts2.Core.Entities.Creatures
{
    public sealed class Creature
    {
        internal readonly List<PowerModel> List = [];
        public Player? Player { get; internal set; }
        public ICombatState? CombatState { get; internal set; }
        public int CurrentHp { get; internal set; }
        public int Block { get; internal set; }
        public bool IsAlive => CurrentHp > 0;
        public bool IsDead => !IsAlive;
        public IReadOnlyList<PowerModel> Powers => List;
        public T? GetPower<T>() where T : PowerModel => List.OfType<T>().FirstOrDefault();
        public int GetPowerAmount<T>() where T : PowerModel => GetPower<T>()?.Amount ?? 0;
        public bool HasPower<T>() where T : PowerModel => GetPower<T>() is not null;
    }
}

namespace MegaCrit.Sts2.Core.Entities.Players
{
    public sealed class Player
    {
        internal readonly Dictionary<PileType, CardPile> Piles =
            Enum.GetValues<PileType>().ToDictionary(t => t, t => new CardPile(t));

        internal readonly List<RelicModel> List = [];
        public required Creature Creature { get; init; }
        public required CharacterModel Character { get; init; }
        public required IRunState RunState { get; init; }
        public PlayerCombatState? PlayerCombatState { get; internal set; }
        public IReadOnlyList<RelicModel> Relics => List;
    }

    public sealed class PlayerCombatState
    {
        public int TurnNumber { get; internal set; }
        public int Energy { get; internal set; }
    }
}

namespace MegaCrit.Sts2.Core.Runs
{
    public interface IRunState
    {
        RunRngSet Rng { get; }
    }

    public sealed class RunRngSet(int seed)
    {
        public Rng CombatTargets { get; } = new(seed);
        public Rng Shuffle { get; } = new(seed + 1);
    }

    public sealed class Rng(int seed)
    {
        private readonly Random _random = new(seed);
        public int Next(int max) => _random.Next(max);

        public T? NextItem<T>(IEnumerable<T> items)
        {
            List<T> list = items.ToList();
            return list.Count == 0 ? default : list[_random.Next(list.Count)];
        }
    }
}

namespace MegaCrit.Sts2.Core.Entities.Powers
{
    public enum PowerType { None, Buff, Debuff }
    public enum PowerStackType { None, Counter, Single }
}

namespace MegaCrit.Sts2.Core.Entities.Relics
{
    public enum RelicRarity { None, Starter, Common, Uncommon, Rare, Shop, Event, Ancient }
}

namespace MegaCrit.Sts2.Core.Entities.Potions
{
    public enum PotionRarity { None, Common, Uncommon, Rare }
    public enum PotionUsage { None, CombatOnly, AnyTime }
}

namespace MegaCrit.Sts2.Core.Entities.Characters
{
    public enum CharacterGender { Neutral, Feminine, Masculine }
}

namespace MegaCrit.Sts2.Core.Combat
{
    public enum CombatSide { None, Player, Enemy }

    public interface ICombatState
    {
        IReadOnlyList<Creature> HittableEnemies { get; }
    }

    public sealed class CombatManager
    {
        public static CombatManager Instance { get; } = new();
        public bool IsOverOrEnding { get; internal set; }
    }
}
