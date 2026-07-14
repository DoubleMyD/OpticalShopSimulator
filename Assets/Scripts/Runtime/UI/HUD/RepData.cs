using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Data class carrying reputation information from the economy system to the HUD.
    /// Fields: currentLevel, currentXP, xpToNextLevel (XP needed to reach the next level).
    /// </summary>
    [System.Serializable]
    public struct RepData
    {
        public int level;
        public float currentXP;
        public float xpToNextLevel;

        public RepData(int level, float currentXP, float xpToNextLevel)
        {
            this.level = level;
            this.currentXP = currentXP;
            this.xpToNextLevel = xpToNextLevel;
        }

        /// <summary>Progress within current level as 0-1.</summary>
        public float progress => Mathf.Clamp01(currentXP / (currentXP + xpToNextLevel));
    }
}
