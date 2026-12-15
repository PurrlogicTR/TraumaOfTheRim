namespace TraumaOfTheRim.Core
{
    /// <summary>Un calmant stabilise sans effacer ; la permanence releve de la politique de recidive.</summary>
    public static class TraumaProgression
    {
        public static TraumaStep Step(TraumaState state)
        {
            return TraumaStep.Heal;
        }
    }
}
