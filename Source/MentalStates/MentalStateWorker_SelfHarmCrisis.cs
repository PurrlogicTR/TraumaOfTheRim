using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Le stade extreme est garanti cote data : seul le MentalStateGiver du stage severe
    // pose cet etat. Ici ne restent que le toggle joueur et le moral.
    public class MentalStateWorker_SelfHarmCrisis : MentalStateWorker
    {
        private const float MoodCeiling = 0.10f;

        public override bool StateCanOccur(Pawn pawn)
        {
            if (!base.StateCanOccur(pawn))
            {
                return false;
            }

            if (TraumaMod.Settings != null && !TraumaMod.Settings.enableSelfHarm)
            {
                return false;
            }

            if (pawn.needs?.mood == null)
            {
                return false;
            }

            if (pawn.needs.mood.CurLevel > MoodCeiling)
            {
                return false;
            }

            return true;
        }
    }
}
