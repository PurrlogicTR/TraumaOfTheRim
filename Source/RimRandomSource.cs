using Verse;

namespace TraumaOfTheRim
{
    // Implementation production de IRandomSource : delegue a Verse.Rand,
    // le RNG du jeu. La logique pure (namespace Core) ne depend ainsi jamais
    // de RimWorld; seul ce pont le fait.
    public class RimRandomSource : TraumaOfTheRim.Core.IRandomSource
    {
        public double NextDouble() => Rand.Value;
    }
}
