using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    public class Recipe_Vivisect : Recipe_Surgery
    {
        private const int GoodwillImpact = -25;

        public override void ApplyOnPawn(
            Pawn pawn,
            BodyPartRecord part,
            Pawn billDoer,
            List<Thing> ingredients,
            Bill bill)
        {
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            if (!pawn.health.hediffSet.HasHediff(TraumaDefOf.Trauma_Vivisected))
            {
                pawn.health.AddHediff(TraumaDefOf.Trauma_Vivisected);
            }

            if (IsViolationOnPawn(pawn, part, billDoer?.Faction))
            {
                ReportViolation(pawn, billDoer, pawn.HomeFaction, GoodwillImpact);
            }

            GameComponent_TraumaWatcher.Get()?.OnSurgeonOperated(billDoer, SurgeryOpKind.Vivisection, pawn);
        }
    }
}
