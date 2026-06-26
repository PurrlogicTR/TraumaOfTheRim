using Verse;

namespace TraumaOfTheRim
{
    // Props def-driven du comp de trauma. Reference le compClass pour que
    // RimWorld instancie HediffComp_Trauma au chargement du HediffDef.
    public class HediffCompProperties_Trauma : HediffCompProperties
    {
        // Jours avant cristallisation. -1 = utiliser le reglage global (ModSettings).
        // Permet a chaque condition d'avoir son propre rythme de cristallisation.
        public float daysToCrystallize = -1f;

        public HediffCompProperties_Trauma()
        {
            compClass = typeof(HediffComp_Trauma);
        }
    }
}
