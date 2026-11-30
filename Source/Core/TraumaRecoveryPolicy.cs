namespace TraumaOfTheRim.Core
{
    public static class TraumaRecoveryPolicy
    {
        public const float BaseRecoveryPerDay = 0.04f;
        public const float RepeatedShockBaseSeverity = 0.15f;
        public const float TherapyRelief = 0.12f;
        public const float RecurrenceInitialSeverity = 0.40f;
        public const float TherapyMinSeverity = 0.45f;
        public const int SocialSupportTicks = 60000;
        public const int TherapySupportTicks = 4 * 60000;
        public const int TherapyCooldownTicks = 4 * 60000;

        public static float RecoveryPerDay(bool supported)
            => supported ? BaseRecoveryPerDay * 2f : BaseRecoveryPerDay;

        public static float RepeatedShockSeverity(bool stabilized)
            => stabilized ? RepeatedShockBaseSeverity * 0.5f : RepeatedShockBaseSeverity;

        public static float InitialSeverity(float current, bool recurrence)
            => recurrence && current < RecurrenceInitialSeverity ? RecurrenceInitialSeverity : current;
    }
}
