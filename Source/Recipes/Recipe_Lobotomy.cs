using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    public class Recipe_Lobotomy : Recipe_Surgery
    {
        private const int GoodwillImpact = -20;

        public override void ApplyOnPawn(
            Pawn pawn,
            BodyPartRecord part,
            Pawn billDoer,
            List<Thing> ingredients,
            Bill bill)
        {
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            if (!pawn.health.hediffSet.HasHediff(TraumaDefOf.Trauma_Lobotomized))
            {
                pawn.health.AddHediff(TraumaDefOf.Trauma_Lobotomized);
            }

            if (pawn.IsPrisonerOfColony && pawn.guest != null)
            {
                pawn.guest.resistance = 0f;
                pawn.guest.will = 0f;
            }

            if (IsViolationOnPawn(pawn, part, billDoer?.Faction))
            {
                ReportViolation(pawn, billDoer, pawn.HomeFaction, GoodwillImpact);
            }

            GameComponent_TraumaWatcher.Get()?.OnSurgeonOperated(billDoer, SurgeryOpKind.Lobotomy, pawn);
        }
    }
}
