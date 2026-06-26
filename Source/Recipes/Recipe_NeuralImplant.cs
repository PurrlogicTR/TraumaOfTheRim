using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Op volontaire sur un colon : pose un implant qui provoque un trauma aigu.
    // Le HediffComp_Trauma attache a Trauma_Acute gere ensuite tout le cycle
    // (polarite, timer, cristallisation). Ce worker ne fait que poser le Hediff.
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
            // L'implant ne provoque l'arc de trauma que sur un colon (cf. IsEligible) :
            // sur un prisonnier, le HediffComp cristalliserait un trait, ce qui n'est pas voulu.
            if (pawn.IsColonist) pawn.health.AddHediff(TraumaDefOf.Trauma_Acute);

            // Module D : l'op marque le chirurgien (maitrise + folie + derive d'empathie).
            GameComponent_TraumaWatcher.Get()?.OnSurgeonOperated(billDoer, SurgeryOpKind.NeuralImplant, pawn);
        }
    }
}
