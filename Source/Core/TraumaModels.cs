namespace TraumaOfTheRim.Core
{
    /// <summary>
    /// Polarite d'un trauma resolu : negatif (Affliction) ou positif (Virtue).
    /// </summary>
    public enum TraumaPolarity
    {
        Affliction,
        Virtue
    }

    /// <summary>
    /// Etape de la machine d'etat aigue d'un trauma a chaque tick de progression.
    /// </summary>
    public enum TraumaStep
    {
        Persist,
        Heal,
        Crystallize
    }

    /// <summary>
    /// Abstraction du generateur de nombres aleatoires pour rendre le tirage testable
    /// hors RimWorld (ou Verse.Rand serait la source en production).
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Renvoie un double dans l'intervalle [0, 1).</summary>
        double NextDouble();
    }

    /// <summary>
    /// Etat immuable d'un trauma aigu. Toute transition produit un nouvel etat.
    /// </summary>
    public struct TraumaState
    {
        public readonly int TicksRemaining;
        public readonly bool UnderTreatment;

        public TraumaState(int ticksRemaining, bool underTreatment)
        {
            TicksRemaining = ticksRemaining;
            UnderTreatment = underTreatment;
        }
    }
}
