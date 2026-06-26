namespace TraumaOfTheRim.Core
{
    /// <summary>
    /// Machine d'etat deterministe de progression d'un trauma aigu. Pure, aucune
    /// dependance RimWorld. Le traitement empeche la cristallisation : c'est la boucle
    /// de gestion voulue (soigner avant que le trauma ne se cristallise definitivement).
    /// </summary>
    public static class TraumaProgression
    {
        /// <summary>
        /// Determine l'etape suivante a partir de l'etat courant.
        /// Priorite : traitement -> Heal, sinon expiration du timer -> Crystallize, sinon Persist.
        /// </summary>
        public static TraumaStep Step(TraumaState state)
        {
            if (state.UnderTreatment)
            {
                return TraumaStep.Heal;
            }

            if (state.TicksRemaining <= 0)
            {
                return TraumaStep.Crystallize;
            }

            return TraumaStep.Persist;
        }
    }
}
