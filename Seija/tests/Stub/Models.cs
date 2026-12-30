using System.Reflection;
using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;

namespace MegaCrit.Sts2.Core.Models
{
    public sealed record ModelId(string Category, string Entry);

    public abstract class AbstractModel
    {
        public ModelId Id { get; internal set; } = null!;
        public bool IsMutable { get; internal set; }
        public bool IsCanonical => !IsMutable;
        public virtual bool ShouldReceiveCombatHooks => false;

        public void AssertMutable()
        {
            if (!IsMutable) throw new InvalidOperationException(Id.Entry + " is canonical");
        }

        internal AbstractModel ToMutableModel()
        {
            AbstractModel copy = (AbstractModel)MemberwiseClone();
            copy.IsMutable = true;
            copy.AfterCloned();
            return copy;
        }

        protected virtual void AfterCloned() { }

        public virtual Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player) => Task.CompletedTask;
        public virtual Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState) => Task.CompletedTask;
        public virtual Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) => Task.CompletedTask;
        public virtual Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;
        public virtual Task BeforeCombatStart() => Task.CompletedTask;

        public virtual bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
        {
            modifiedCost = originalCost;
            return false;
        }
    }

    public abstract class CardModel(int cost, CardType type, CardRarity rarity, TargetType target) : AbstractModel
    {
        private DynamicVarSet? _vars;
        private HashSet<CardKeyword>? _keywords;

        public CardType Type => type;
        public CardRarity Rarity => rarity;
        public TargetType TargetType => target;
        public Player Owner { get; internal set; } = null!;
        public ICombatState? CombatState => Owner?.Creature.CombatState;
        public CardPile? Pile { get; internal set; }
        public CardEnergyCost EnergyCost { get; private set; } = null!;
        public DynamicVarSet DynamicVars => _vars ??= new DynamicVarSet(CanonicalVars, this);
        public IReadOnlyCollection<CardKeyword> Keywords => _keywords ??= [.. CanonicalKeywords];
        public bool IsUpgraded { get; private set; }
        public bool ShouldGlowGold => ShouldGlowGoldInternal;
        public IEnumerable<IHoverTip> HoverTips => ExtraHoverTips;
        public CardPoolModel Pool => ModelDb.AllCardPools.First(p => p.AllCards.Any(c => c.Id == Id));
        public string PortraitPath => $"res://images/packed/card_portraits/{Pool.Title}/{Id.Entry.ToLowerInvariant()}.png";
        public Texture2D Portrait => null!;
        public virtual bool GainsBlock => false;
        public virtual IEnumerable<CardKeyword> CanonicalKeywords => [];
        protected virtual HashSet<CardTag> CanonicalTags => [];
        protected virtual IEnumerable<DynamicVar> CanonicalVars => [];
        protected virtual IEnumerable<IHoverTip> ExtraHoverTips => [];
        protected virtual bool ShouldGlowGoldInternal => false;
        protected virtual Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;
        protected virtual void OnUpgrade() { }

        internal Task Play(PlayerChoiceContext context, CardPlay play) => OnPlay(context, play);

        protected void AddKeyword(CardKeyword keyword) => _keywords = [.. Keywords, keyword];
        public void InvokeEnergyCostChanged() { }

        public void Upgrade()
        {
            AssertMutable();
            IsUpgraded = true;
            OnUpgrade();
        }

        public CardModel CreateClone() => (CardModel)ToMutableModel();

        protected override void AfterCloned()
        {
            DynamicVarSet source = DynamicVars;
            _vars = new DynamicVarSet(source.Values.Select(v => v.Clone()), this);
            _keywords = [.. Keywords];
            EnergyCost = new CardEnergyCost(this, EnergyCost?.Canonical ?? cost);
            Pile = null;
        }
    }

    public abstract class PowerModel : AbstractModel
    {
        public Creature Owner { get; internal set; } = null!;
        public int Amount { get; internal set; }
        public ICombatState CombatState => Owner.CombatState!;
        public int Flashes { get; private set; }
        public abstract PowerType Type { get; }
        public abstract PowerStackType StackType { get; }
        public Texture2D Icon => null!;
        protected virtual IEnumerable<IHoverTip> ExtraHoverTips => [];
        protected void Flash() => Flashes++;
    }

    public abstract class RelicModel : AbstractModel
    {
        private DynamicVarSet? _vars;

        public Player Owner { get; internal set; } = null!;
        public DynamicVarSet DynamicVars => _vars ??= new DynamicVarSet(CanonicalVars, null);
        public abstract RelicRarity Rarity { get; }
        public virtual bool ShowCounter => false;
        public virtual int DisplayAmount => 0;
        public Texture2D Icon => null!;
        public Texture2D IconOutline => null!;
        public Texture2D BigIcon => null!;
        protected virtual IEnumerable<DynamicVar> CanonicalVars => [];
        protected virtual IEnumerable<IHoverTip> ExtraHoverTips => [];
        protected void Flash() { }
        protected void InvokeDisplayAmountChanged() { }
    }

    public abstract class PotionModel : AbstractModel
    {
        private DynamicVarSet? _vars;

        public Player Owner { get; internal set; } = null!;
        public DynamicVarSet DynamicVars => _vars ??= new DynamicVarSet(CanonicalVars, null);
        public abstract PotionRarity Rarity { get; }
        public abstract PotionUsage Usage { get; }
        public abstract TargetType TargetType { get; }
        public virtual IEnumerable<IHoverTip> ExtraHoverTips => [];
        protected virtual IEnumerable<DynamicVar> CanonicalVars => [];
        protected virtual Task OnUse(PlayerChoiceContext choiceContext, Creature? target) => Task.CompletedTask;
        internal Task Use(PlayerChoiceContext context, Creature? target) => OnUse(context, target);
        protected static void AssertValidForTargetedPotion(Creature? target) => ArgumentNullException.ThrowIfNull(target);
    }

    public abstract class OrbModel : AbstractModel;

    public abstract class CharacterModel : AbstractModel
    {
        public abstract CharacterGender Gender { get; }
        protected abstract CharacterModel? UnlocksAfterRunAs { get; }
        public abstract Color NameColor { get; }
        public abstract int StartingHp { get; }
        public abstract int StartingGold { get; }
        public abstract CardPoolModel CardPool { get; }
        public abstract PotionPoolModel PotionPool { get; }
        public abstract RelicPoolModel RelicPool { get; }
        public abstract IEnumerable<CardModel> StartingDeck { get; }
        public abstract IReadOnlyList<RelicModel> StartingRelics { get; }
        public abstract float AttackAnimDelay { get; }
        public abstract float CastAnimDelay { get; }
        public virtual float PowerUpAnimDelay => CastAnimDelay;
        public virtual Color EnergyLabelOutlineColor => default;
        public virtual Color DialogueColor => default;
        public virtual VfxColor SpeechBubbleColor => VfxColor.Blue;
        public virtual Color MapDrawingColor => default;
        public virtual Color RemoteTargetingLineColor => default;
        public virtual Color RemoteTargetingLineOutline => default;
        public abstract List<string> GetArchitectAttackVfx();
        public IEnumerable<string> AssetPathsCharacterSelect => [];
        public IEnumerable<string> AssetPaths => [];
        public Texture2D CharacterSelectIcon => null!;
        public Texture2D IconTexture => null!;
        public Texture2D MapMarker => null!;
    }

    public abstract class CardPoolModel : AbstractModel
    {
        private CardModel[]? _cards;

        public abstract string Title { get; }
        public abstract string EnergyColorName { get; }
        public abstract string CardFrameMaterialPath { get; }
        public abstract Color DeckEntryCardColor { get; }
        public virtual Color EnergyOutlineColor => default;
        public abstract bool IsColorless { get; }
        public string EnergyIconPath => $"res://images/packed/energy_icons/energy_{EnergyColorName}.png";
        protected abstract CardModel[] GenerateAllCards();
        public IEnumerable<CardModel> AllCards => _cards ??= GenerateAllCards();
    }

    public abstract class RelicPoolModel : AbstractModel
    {
        public abstract string EnergyColorName { get; }
        public virtual Color LabOutlineColor => default;
        protected abstract IEnumerable<RelicModel> GenerateAllRelics();
        public IEnumerable<RelicModel> AllRelics => GenerateAllRelics();
    }

    public abstract class PotionPoolModel : AbstractModel
    {
        public abstract string EnergyColorName { get; }
        public virtual Color LabOutlineColor => default;
        protected abstract IEnumerable<PotionModel> GenerateAllPotions();
        public IEnumerable<PotionModel> AllPotions => GenerateAllPotions();
    }

    public static class ModelDb
    {
        private static readonly Dictionary<Type, AbstractModel> s_models = [];

        public static IEnumerable<CharacterModel> AllCharacters => s_models.Values.OfType<CharacterModel>().ToArray();
        public static IEnumerable<PowerModel> AllPowers => s_models.Values.OfType<PowerModel>();
        public static IEnumerable<CardPoolModel> AllCardPools => s_models.Values.OfType<CardPoolModel>();
        public static IEnumerable<AbstractModel> All => s_models.Values;

        public static void Init() { }

        public static void Load(params Assembly[] assemblies)
        {
            foreach (Type type in assemblies.SelectMany(a => a.GetTypes()).Where(t => t.IsSubclassOf(typeof(AbstractModel)) && !t.IsAbstract))
            {
                AbstractModel model = (AbstractModel)Activator.CreateInstance(type)!;
                model.Id = GetId(type);
                s_models.Add(type, model);
            }
        }

        public static ModelId GetId<T>() where T : AbstractModel => GetId(typeof(T));

        public static ModelId GetId(Type type)
        {
            Type root = type;
            while (root.BaseType != typeof(AbstractModel)) root = root.BaseType!;
            return new ModelId(root.Name, Regex.Replace(type.Name, "(?<=[A-Za-z0-9])(?=[A-Z])", "_").ToUpperInvariant());
        }

        public static T GetById<T>(ModelId id) where T : AbstractModel => (T)s_models.Values.First(m => m.Id == id);
        public static T Character<T>() where T : CharacterModel => (T)s_models[typeof(T)];
        public static T Card<T>() where T : CardModel => (T)s_models[typeof(T)];
        public static T Relic<T>() where T : RelicModel => (T)s_models[typeof(T)];
        public static T Potion<T>() where T : PotionModel => (T)s_models[typeof(T)];
        public static T Power<T>() where T : PowerModel => (T)s_models[typeof(T)];
        public static T CardPool<T>() where T : CardPoolModel => (T)s_models[typeof(T)];
        public static T RelicPool<T>() where T : RelicPoolModel => (T)s_models[typeof(T)];
        public static T PotionPool<T>() where T : PotionPoolModel => (T)s_models[typeof(T)];
    }
}

namespace MegaCrit.Sts2.Core.Models.Powers
{
    public abstract class StubPower(PowerType type) : PowerModel
    {
        public override PowerType Type => type;
        public override PowerStackType StackType => PowerStackType.Counter;
    }

    public sealed class StrengthPower() : StubPower(PowerType.Buff);
    public sealed class DexterityPower() : StubPower(PowerType.Buff);
    public sealed class WeakPower() : StubPower(PowerType.Debuff);
    public sealed class VulnerablePower() : StubPower(PowerType.Debuff);
}

namespace MegaCrit.Sts2.Core.Models.RelicPools
{
    public sealed class EventRelicPool : RelicPoolModel
    {
        public override string EnergyColorName => "colorless";
        protected override IEnumerable<RelicModel> GenerateAllRelics() => [];
    }
}

namespace MegaCrit.Sts2.Core.Models.Relics
{
    public abstract class StubRelic : RelicModel
    {
        public override RelicRarity Rarity => RelicRarity.Rare;
    }

    public sealed class ArchaicTooth : StubRelic
    {
        private static Dictionary<ModelId, CardModel> TranscendenceUpgrades => [];
    }

    public sealed class TouchOfOrobas : StubRelic
    {
        private static Dictionary<ModelId, RelicModel> RefinementUpgrades => [];
    }

    public sealed class YummyCookie : StubRelic
    {
        private CharacterModel? _cachedRandomCharacter;
        private string IconBaseName => "yummy_cookie_ironclad";
    }
}

namespace MegaCrit.Sts2.Core.Models.Events
{
    public sealed class ColorfulPhilosophers
    {
        private static IEnumerable<CardPoolModel> CardPoolColorOrder => [];
    }
}
