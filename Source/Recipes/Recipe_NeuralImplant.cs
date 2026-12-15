using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    public class Recipe_NeuralImplant : Recipe_Surgery
    {
        public override void ApplyOnPawn(
            Pawn pawn,
            BodyPartRecord part,
            Pawn billDoer,
            List<Thing> ingredients,
            Bill bill)
        {
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);
            // Colon seulement : sur un prisonnier, le comp cristalliserait un trait.
            if (pawn.IsColonist)
            {
                TraumaTriggers.ApplyCondition(
                    pawn,
                    TraumaDefOf.Trauma_Acute,
                    "Trauma_Cause_NeuralImplant");
            }

            GameComponent_TraumaWatcher.Get()?.OnSurgeonOperated(billDoer, SurgeryOpKind.NeuralImplant, pawn);
        }
    }
}
