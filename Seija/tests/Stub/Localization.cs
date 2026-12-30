using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MegaCrit.Sts2.Core.Localization
{
    public sealed class LocString(string table, string key)
    {
        public string Table => table;
        public string Key => key;
        public static bool Exists(string table, string key) => true;
    }
}

namespace MegaCrit.Sts2.Core.HoverTips
{
    public interface IHoverTip;
    public readonly struct HoverTip(LocString title, LocString description) : IHoverTip
    {
        public Localization.LocString Title => title;
        public Localization.LocString Description => description;
    }

    public static class HoverTipFactory
    {
        public static IHoverTip FromPower<T>() where T : PowerModel => new HoverTip(
            new("powers", ModelDb.GetId<T>().Entry + ".title"), new("powers", ModelDb.GetId<T>().Entry + ".description"));
    }
}

namespace MegaCrit.Sts2.Core.Localization.DynamicVars
{
    public class DynamicVar(string name, decimal value)
    {
        public string Name => name;
        public decimal BaseValue { get; private set; } = value;
        public int IntValue => (int)BaseValue;
        internal DynamicVarSet Set { get; set; } = null!;
        public void UpgradeValueBy(decimal amount) => BaseValue += amount;
        internal DynamicVar Clone() => (DynamicVar)MemberwiseClone();
    }

    public class IntVar(string name, decimal value) : DynamicVar(name, value);
    public class CardsVar(int value) : DynamicVar("Cards", value);
    public class RepeatVar(int value) : DynamicVar("Repeat", value);
    public class EnergyVar(int value) : DynamicVar("Energy", value);
    public class CalculationBaseVar(decimal value) : DynamicVar("CalculationBase", value);
    public class CalculationExtraVar(decimal value) : DynamicVar("CalculationExtra", value);
    public class ExtraDamageVar(decimal value) : DynamicVar("ExtraDamage", value);
    public class PowerVar<T>(decimal value) : DynamicVar(typeof(T).Name, value) where T : PowerModel;

    public class DamageVar(decimal value, ValueProp props) : DynamicVar("Damage", value)
    {
        public ValueProp Props => props;
    }

    public class BlockVar(decimal value, ValueProp props) : DynamicVar("Block", value)
    {
        public ValueProp Props => props;
    }

    public class CalculatedVar(string name) : DynamicVar(name, 0)
    {
        private Func<CardModel, Creature?, decimal> _multiplier = (_, _) => 0;

        protected virtual string Extra => "CalculationExtra";

        public CalculatedVar WithMultiplier(Func<CardModel, Creature?, decimal> multiplierCalc)
        {
            _multiplier = multiplierCalc;
            return this;
        }

        public decimal Calculate(Creature? target) =>
            Set["CalculationBase"].BaseValue + Set[Extra].BaseValue * _multiplier(Set.Card!, target);
    }

    public class CalculatedDamageVar(ValueProp props) : CalculatedVar("CalculatedDamage")
    {
        public ValueProp Props => props;
        protected override string Extra => "ExtraDamage";
    }

    public class CalculatedBlockVar(ValueProp props) : CalculatedVar("CalculatedBlock")
    {
        public ValueProp Props => props;
    }

    public sealed class DynamicVarSet
    {
        private readonly Dictionary<string, DynamicVar> _vars = [];

        internal DynamicVarSet(IEnumerable<DynamicVar> vars, CardModel? card)
        {
            Card = card;
            foreach (DynamicVar var in vars)
            {
                _vars.Add(var.Name, var);
                var.Set = this;
            }
        }

        internal CardModel? Card { get; }
        public DynamicVar this[string name] => _vars[name];
        public IEnumerable<DynamicVar> Values => _vars.Values;
        public DamageVar Damage => (DamageVar)this["Damage"];
        public BlockVar Block => (BlockVar)this["Block"];
        public CardsVar Cards => (CardsVar)this["Cards"];
        public EnergyVar Energy => (EnergyVar)this["Energy"];
        public RepeatVar Repeat => (RepeatVar)this["Repeat"];
        public ExtraDamageVar ExtraDamage => (ExtraDamageVar)this["ExtraDamage"];
        public CalculatedDamageVar CalculatedDamage => (CalculatedDamageVar)this["CalculatedDamage"];
        public CalculatedBlockVar CalculatedBlock => (CalculatedBlockVar)this["CalculatedBlock"];
    }
}
