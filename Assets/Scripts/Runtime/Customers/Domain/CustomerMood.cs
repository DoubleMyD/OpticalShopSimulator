using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Customer mood computed from remaining patience percentage.
    /// Can be queried by UI billboards, audio barks, and animations.
    /// </summary>
    public enum CustomerMoodState
    {
        Content,    // > 70% patience
        Neutral,    // 40% - 70% patience
        Impatient,  // 15% - 40% patience
        Angry       // <= 15% patience
    }

    public static class CustomerMoodEvaluator
    {
        public static CustomerMoodState Evaluate(float currentPatience, float maxPatience)
        {
            if (maxPatience <= 0f) return CustomerMoodState.Angry;
            float ratio = Mathf.Clamp01(currentPatience / maxPatience);

            if (ratio > 0.70f) return CustomerMoodState.Content;
            if (ratio > 0.40f) return CustomerMoodState.Neutral;
            if (ratio > 0.15f) return CustomerMoodState.Impatient;
            return CustomerMoodState.Angry;
        }
    }
}

