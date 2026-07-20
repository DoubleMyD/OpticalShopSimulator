namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Data class carrying wallet money information from the economy system to the HUD.
    /// </summary>
    [System.Serializable]
    public struct MoneyData
    {
        public float amount;

        public MoneyData(float amount) => this.amount = amount;

        /// <summary>Formatted as currency: "$1,234.56".</summary>
        public string formatted => $"${amount:N2}";
    }
}
