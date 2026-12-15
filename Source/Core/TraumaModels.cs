namespace TraumaOfTheRim.Core
{
    public enum TraumaPolarity
    {
        Affliction,
        Virtue
    }

    public enum TraumaStep
    {
        Persist,
        Heal,
        Crystallize
    }

    /// <summary>Rend le tirage testable hors RimWorld.</summary>
    public interface IRandomSource
    {
        double NextDouble();
    }

    /// <summary>Etat immuable : toute transition produit un nouvel etat.</summary>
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
