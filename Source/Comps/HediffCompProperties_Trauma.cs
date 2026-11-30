using Verse;

namespace TraumaOfTheRim
{
    // Props def-driven du comp de trauma. Reference le compClass pour que
    // RimWorld instancie HediffComp_Trauma au chargement du HediffDef.
    public class HediffCompProperties_Trauma : HediffCompProperties
    {
        // Champ historique conserve pour que les anciens addons XML continuent a charger.
        // La boucle passive utilise des jours graves cumules, pas un timer par condition.
        public float daysToCrystallize = -1f;

        public HediffCompProperties_Trauma()
        {
            compClass = typeof(HediffComp_Trauma);
        }
    }
}
