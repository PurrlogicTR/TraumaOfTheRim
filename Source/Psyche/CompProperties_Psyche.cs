using Verse;

namespace Psyche
{
    // Vide : injecte par PsycheCompInjector, l'existence de la classe suffit.
    public class CompProperties_Psyche : CompProperties
    {
        public CompProperties_Psyche()
        {
            compClass = typeof(CompPsyche);
        }
    }
}
