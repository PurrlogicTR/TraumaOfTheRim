namespace TraumaOfTheRim.Core
{
    // Stress pousse par un autre mod dans la jauge de stress (en jours), la meme
    // que celle nourrie par les crises mentales vanilla.
    public static class TraumaExternalStressPolicy
    {
        // Plafond par appel : deux crises mentales (2 x 1.5 jour). Un mod tiers ne
        // peut pas faire emerger une condition en un seul appel (seuil minimal : 6 jours).
        public const float MaxDaysPerCall = 3f;

        public static float ClampDays(float days)
        {
            if (float.IsNaN(days) || days <= 0f) return 0f;
            return days > MaxDaysPerCall ? MaxDaysPerCall : days;
        }
    }
}
