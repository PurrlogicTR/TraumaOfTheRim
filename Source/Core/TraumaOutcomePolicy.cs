namespace TraumaOfTheRim.Core
{
    public static class TraumaOutcomePolicy
    {
        public const float MinimumPositiveChance = 2f / 3f;
        public const float MaximumPositiveChance = 0.90f;

        public static float NormalizePositiveChance(float configured)
        {
            if (configured < MinimumPositiveChance) return MinimumPositiveChance;
            if (configured > MaximumPositiveChance) return MaximumPositiveChance;
            return configured;
        }
    }
}
