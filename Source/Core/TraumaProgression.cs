namespace TraumaOfTheRim.Core
{
    /// <summary>
    /// Machine d'etat deterministe de progression d'un trauma aigu. Pure, aucune
    /// dependance RimWorld. Un episode recupere naturellement ; un calmant le stabilise
    /// sans l'effacer. La permanence est geree separement par la politique de recidive.
    /// </summary>
    public static class TraumaProgression
    {
        /// <summary>
        /// Determine l'etape suivante a partir de l'etat courant.
        /// </summary>
        public static TraumaStep Step(TraumaState state)
        {
            return TraumaStep.Heal;
        }
    }
}
