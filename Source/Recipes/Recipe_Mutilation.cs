using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    public class Recipe_Mutilation : Recipe_Surgery
    {
        private const int GoodwillImpact = -15;

        public override void ApplyOnPawn(
            Pawn pawn,
            BodyPartRecord part,
            Pawn billDoer,
            List<Thing> ingredients,
            Bill bill)
        {
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            HediffDef toAdd = recipe?.GetModExtension<MutilationExtension>()?.hediff;
            if (toAdd != null && !pawn.health.hediffSet.HasHediff(toAdd))
            {
                pawn.health.AddHediff(toAdd);
            }

            // Colon seulement : la cristallisation est un arc colon (cf. IsEligible).
            if (pawn.IsColonist)
            {
                TraumaTriggers.ApplyCondition(
                    pawn,
                    TraumaDefOf.Trauma_Acute,
                    "Trauma_Cause_Mutilation");
            }

            if (IsViolationOnPawn(pawn, part, billDoer?.Faction))
            {
                ReportViolation(pawn, billDoer, pawn.HomeFaction, GoodwillImpact);
            }

            GameComponent_TraumaWatcher.Get()?.OnSurgeonOperated(billDoer, SurgeryOpKind.Mutilation, pawn);
        }
    }
}
