namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Data class carrying reputation information from the economy system to the HUD.
    /// </summary>
    [System.Serializable]
    public struct RepData
    {
        public int level;
        public float currentXP;
        public float maxXP;

        public RepData(int level, float currentXP, float maxXP)
        {
            this.level = level;
            this.currentXP = currentXP;
            this.maxXP = maxXP;
        }

        /// <summary>Progress within current level as 0-1.</summary>
        public float progress => maxXP > 0f ? Mathf.Clamp01(currentXP / maxXP) : 0f;
    }
}
