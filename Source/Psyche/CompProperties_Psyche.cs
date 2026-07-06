using Verse;

namespace Psyche
{
    // Proprietes du comp. Aucune option pour l'instant : le comp est injecte par code
    // (PsycheCompInjector) sur toutes les races eligibles, pas declare en XML par race.
    // L'existence de cette classe suffit a faire fonctionner le comp.
    public class CompProperties_Psyche : CompProperties
    {
        public CompProperties_Psyche()
        {
            compClass = typeof(CompPsyche);
        }
    }
}
