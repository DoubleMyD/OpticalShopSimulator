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
        public float progress; // Value clamped between 0.0f and 1.0f

        public RepData(int level, float currentXP, float xpToNextLevel, float progress)
        {
            this.level = level;
            this.currentXP = currentXP;
            this.xpToNextLevel = xpToNextLevel;
            this.progress = progress;
        }
    }
}
