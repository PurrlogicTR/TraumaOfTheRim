using Verse;

namespace TraumaOfTheRim
{
    // Seul pont vers Verse.Rand : le Core pur reste testable hors RimWorld.
    public class RimRandomSource : TraumaOfTheRim.Core.IRandomSource
    {
        public double NextDouble() => Rand.Value;
    }
}
