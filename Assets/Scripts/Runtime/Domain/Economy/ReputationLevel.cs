using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
    public class ReputationLevel : ValueObject
    {
        public int Level { get; }
        public int XPRequired { get; }
        public string Title { get; }
        public int TargetDailyTraffic { get; }
        public decimal DailyGrossTarget { get; }
        public decimal DailyNetTarget { get; }

        public ReputationLevel(int level, int xpRequired, string title, int targetDailyTraffic, decimal dailyGrossTarget, decimal dailyNetTarget)
        {
            Level = level;
            XPRequired = xpRequired;
            Title = title;
            TargetDailyTraffic = targetDailyTraffic;
            DailyGrossTarget = dailyGrossTarget;
            DailyNetTarget = dailyNetTarget;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Level;
            yield return XPRequired;
        }
    }
}

