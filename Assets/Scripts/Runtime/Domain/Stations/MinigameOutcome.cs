using System;

namespace OpticalShop.Domain.Stations
{
    /// <summary>
    /// Common outcome record produced by any station minigame session.
    /// Pure C# domain model.
    /// </summary>
    public class MinigameOutcome
    {
        public bool IsSuccess { get; }
        public bool IsPerfectFit { get; }
        public bool IsShattered { get; }
        public decimal FeeEarned { get; }
        public int XPDelta { get; }
        public string Note { get; }

        public MinigameOutcome(
            bool isSuccess,
            bool isPerfectFit = false,
            bool isShattered = false,
            decimal feeEarned = 0m,
            int xpDelta = 0,
            string note = null)
        {
            IsSuccess = isSuccess;
            IsPerfectFit = isPerfectFit;
            IsShattered = isShattered;
            FeeEarned = feeEarned;
            XPDelta = xpDelta;
            Note = note;
        }

        public static MinigameOutcome Failure(string note, int xpPenalty = 0) =>
            new MinigameOutcome(false, false, false, 0m, xpPenalty, note);

        public static MinigameOutcome Shatter(string note) =>
            new MinigameOutcome(false, false, true, 0m, 0, note);

        public static MinigameOutcome Success(decimal feeEarned, int xpDelta, bool isPerfectFit = false, string note = null) =>
            new MinigameOutcome(true, isPerfectFit, false, feeEarned, xpDelta, note);
    }
}
