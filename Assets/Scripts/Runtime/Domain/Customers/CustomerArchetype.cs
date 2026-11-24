using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Customers
{
    public enum CustomerArchetypeType
    {
        Risparmiatore,
        Standard,
        Professionista
    }

    /// <summary>
    /// Value Object representing customer archetype attributes per GDD Section 6.
    /// </summary>
    public class CustomerArchetype : ValueObject
    {
        public CustomerArchetypeType Type { get; }
        public string Name => Type.ToString();
        public decimal BudgetMultiplierMax { get; }
        public float BasePatienceDecayRate { get; } // units/second

        public CustomerArchetype(CustomerArchetypeType type, decimal budgetMultiplierMax, float basePatienceDecayRate)
        {
            Type = type;
            BudgetMultiplierMax = budgetMultiplierMax;
            BasePatienceDecayRate = basePatienceDecayRate;
        }

        // Canonical archetypes matching GDD Section 6
        public static readonly CustomerArchetype Risparmiatore =
            new CustomerArchetype(CustomerArchetypeType.Risparmiatore, 1.15m, 1.4f);

        public static readonly CustomerArchetype Standard =
            new CustomerArchetype(CustomerArchetypeType.Standard, 1.35m, 2.0f);

        public static readonly CustomerArchetype Professionista =
            new CustomerArchetype(CustomerArchetypeType.Professionista, 1.80m, 2.8f);

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Type;
            yield return BudgetMultiplierMax;
            yield return BasePatienceDecayRate;
        }
    }
}

