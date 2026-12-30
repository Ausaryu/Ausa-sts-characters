using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MegaCrit.Sts2.Core.ValueProps
{
    [Flags]
    public enum ValueProp { None = 0, Move = 1, Unpowered = 2, Unblockable = 4 }
}

namespace MegaCrit.Sts2.Core.CardSelection
{
    public readonly struct CardSelectorPrefs(LocString prompt, int count)
    {
        public LocString Prompt => prompt;
        public int Count => count;
    }
}

namespace MegaCrit.Sts2.Core.GameActions.Multiplayer
{
    public abstract class PlayerChoiceContext;
    public sealed class BlockingPlayerChoiceContext : PlayerChoiceContext;
}

namespace MegaCrit.Sts2.Core.Commands
{
    public static class DamageCmd
    {
        public static AttackCommand Attack(decimal amount) => new(_ => amount);
        public static AttackCommand Attack(CalculatedDamageVar amount) => new(amount.Calculate);
    }

    public static class CreatureCmd
    {
        public static Task Damage(PlayerChoiceContext ctx, Creature target, decimal amount, ValueProp props, Creature? dealer)
        {
            if (target.IsDead) return Task.CompletedTask;
            if (!props.HasFlag(ValueProp.Unpowered))
            {
                amount += dealer?.GetPowerAmount<StrengthPower>() ?? 0;
                if (dealer?.HasPower<WeakPower>() == true) amount *= .75m;
                if (target.HasPower<VulnerablePower>()) amount *= 1.5m;
            }

            int left = Math.Max(0, (int)amount);
            int blocked = Math.Min(left, target.Block);
            target.Block -= blocked;
            target.CurrentHp = Math.Max(0, target.CurrentHp - left + blocked);
            if (target.Player is null && target.CombatState!.HittableEnemies.Count == 0) CombatManager.Instance.IsOverOrEnding = true;
            return Task.CompletedTask;
        }

        public static async Task Damage(PlayerChoiceContext ctx, IEnumerable<Creature> targets, decimal amount, ValueProp props, Creature? dealer)
        {
            foreach (Creature target in targets.ToList()) await Damage(ctx, target, amount, props, dealer);
        }

        public static Task GainBlock(Creature creature, BlockVar block, CardPlay? play) => GainBlock(creature, block.BaseValue, block.Props, play);

        public static Task GainBlock(Creature creature, decimal amount, ValueProp props, CardPlay? play, bool fast = false)
        {
            if (!props.HasFlag(ValueProp.Unpowered)) amount += creature.GetPowerAmount<DexterityPower>();
            creature.Block += Math.Max(0, (int)amount);
            return Task.CompletedTask;
        }

        public static Task TriggerAnim(Creature creature, string trigger, float delay) => Task.CompletedTask;
    }

    public static class PowerCmd
    {
        public static Task<T?> Apply<T>(PlayerChoiceContext ctx, Creature target, decimal amount, Creature? applier, CardModel? source, bool silent = false)
            where T : PowerModel
        {
            if (target.IsDead) return Task.FromResult<T?>(null);
            if (target.GetPower<T>() is { } power)
            {
                if (power.StackType == PowerStackType.Counter) power.Amount += (int)amount;
                return Task.FromResult<T?>(power);
            }

            power = (T)ModelDb.Power<T>().ToMutableModel();
            power.Owner = target;
            power.Amount = (int)amount;
            target.List.Add(power);
            return Task.FromResult<T?>(power);
        }

        public static Task Remove(PowerModel? power)
        {
            power?.Owner.List.Remove(power);
            return Task.CompletedTask;
        }
    }

    public static class PlayerCmd
    {
        public static Task GainEnergy(decimal amount, Player player)
        {
            player.PlayerCombatState!.Energy += (int)amount;
            return Task.CompletedTask;
        }
    }

    public static class CardPileCmd
    {
        public const int HandLimit = 10;

        public static Task<IEnumerable<CardModel>> Draw(PlayerChoiceContext ctx, decimal count, Player player)
        {
            List<CardModel> drawn = [], draw = player.Piles[PileType.Draw].List, discard = player.Piles[PileType.Discard].List;
            while (drawn.Count < count && player.Piles[PileType.Hand].Cards.Count < HandLimit)
            {
                if (draw.Count == 0)
                {
                    draw.AddRange(discard.OrderBy(_ => player.RunState.Rng.Shuffle.Next(1 << 30)));
                    discard.Clear();
                    foreach (CardModel shuffled in draw) shuffled.Pile = player.Piles[PileType.Draw];
                }

                if (draw.Count == 0) break;
                CardModel card = draw[0];
                Move(card, PileType.Hand);
                drawn.Add(card);
            }

            return Task.FromResult<IEnumerable<CardModel>>(drawn);
        }

        internal static void Move(CardModel card, PileType pile)
        {
            card.Pile?.List.Remove(card);
            card.Pile = card.Owner.Piles[pile];
            card.Pile.List.Add(card);
        }
    }

    public static class CardSelectCmd
    {
        internal static Func<List<CardModel>, int, List<CardModel>> Choose { get; set; } = (options, count) => options.Take(count).ToList();

        public static Task<IEnumerable<CardModel>> FromHand(
            PlayerChoiceContext ctx, Player player, CardSelectorPrefs prefs, Func<CardModel, bool>? filter, AbstractModel source) =>
            Task.FromResult<IEnumerable<CardModel>>(
                Choose(player.Piles[PileType.Hand].Cards.Where(c => filter?.Invoke(c) ?? true).ToList(), prefs.Count));
    }
}

namespace MegaCrit.Sts2.Core.Commands.Builders
{
    public sealed class AttackCommand(Func<Creature?, decimal> amount)
    {
        private CardModel _card = null!;
        private int _hits = 1;
        private Creature? _target;
        private ICombatState? _all;

        public AttackCommand FromCard(CardModel card, CardPlay? play) { _card = card; return this; }
        public AttackCommand WithHitCount(int hits) { _hits = hits; return this; }
        public AttackCommand WithHitFx(string? vfx = null, string? sfx = null, string? tmpSfx = null) => this;
        public AttackCommand Targeting(Creature target) { _target = target; return this; }
        public AttackCommand TargetingAllOpponents(ICombatState state) { _all = state; return this; }

        public async Task<AttackCommand> Execute(PlayerChoiceContext? ctx)
        {
            for (int i = 0; i < _hits; i++)
            {
                foreach (Creature target in _all?.HittableEnemies.ToList() ?? [_target!])
                {
                    await CreatureCmd.Damage(ctx!, target, amount(target), ValueProp.Move, _card.Owner.Creature);
                }
            }

            return this;
        }
    }
}
