using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Module D (Slice 3). Mutilation generique : pose le hediff defini dans la
    // MutilationExtension de la recipe, plus un trauma aigu, et marque le chirurgien.
    // Reutilise par plusieurs ops (acide au visage, estropier, ...).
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

            // Etre mutile, c'est traumatisant : on alimente le systeme de trauma aigu.
            // SEULEMENT sur un colon : le trauma/cristallisation est un arc colon (cf. IsEligible).
            // Un prisonnier encaisse la blessure + le mood, mais pas l'arc de trauma.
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
