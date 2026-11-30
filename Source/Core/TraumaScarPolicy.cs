using System;

namespace TraumaOfTheRim.Core
{
    public static class TraumaScarPolicy
    {
        public const int RequiredSevereTicks = 6 * 60000;

        public static bool CanCrystallize(bool recurrenceEligible, int severeTicks)
            => recurrenceEligible && severeTicks >= RequiredSevereTicks;

        public static int AccumulateSevereTicks(int current, bool isSevere, int delta)
        {
            if (!isSevere || delta <= 0)
            {
                return current;
            }

            long accumulated = (long)current + delta;
            return accumulated >= int.MaxValue ? int.MaxValue : (int)accumulated;
        }
    }
}
