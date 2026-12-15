using Verse;

namespace TraumaOfTheRim
{
    public class HediffCompProperties_Trauma : HediffCompProperties
    {
        // Conserve pour que les anciens addons XML chargent ; ignore par la boucle passive.
        public float daysToCrystallize = -1f;

        public HediffCompProperties_Trauma()
        {
            compClass = typeof(HediffComp_Trauma);
        }
    }
}
