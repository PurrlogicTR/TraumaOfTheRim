using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Eligibilite de la crise d'automutilation.
    //
    // Gating en trois couches, par construction :
    //   1. Stade extreme : assure cote DATA. L'etat n'est pose que via le
    //      MentalStateGiver place sur le STAGE SEVERE des conditions a risque
    //      (fait par l'agent conditions). Le worker n'a donc pas a coder en dur un
    //      HediffDef precis : tant que l'unique chemin d'entree est ce giver, la
    //      severite est deja garantie haute.
    //   2. Moral effondre : verifie ici (pawn.needs.mood.CurLevel sous un plancher).
    //   3. Toggle joueur : si enableSelfHarm est false, l'etat est refuse en amont.
    //
    // base.StateCanOccur applique deja : caravane, prisonnier/esclave, colonistsOnly,
    // downed, worldPawn, requiredCapacities. On chaine dessus sans le rejouer.
    public class MentalStateWorker_SelfHarmCrisis : MentalStateWorker
    {
        // Moral effondre : la crise ne sort qu'au creux le plus profond.
        private const float MoodCeiling = 0.10f;

        public override bool StateCanOccur(Pawn pawn)
        {
            if (!base.StateCanOccur(pawn))
            {
                return false;
            }

            // Toggle de confort : palier entierement neutralise.
            if (TraumaMod.Settings != null && !TraumaMod.Settings.enableSelfHarm)
            {
                return false;
            }

            // Gate moral. Pas de mood need = pas de crise (securite, non humanlike).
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
