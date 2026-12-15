using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    public class Recipe_Experiment : Recipe_Surgery
    {
        private const float DamageAmount = 8f;
        private const int GoodwillImpact = -8;

        public override void ApplyOnPawn(
            Pawn pawn,
            BodyPartRecord part,
            Pawn billDoer,
            List<Thing> ingredients,
            Bill bill)
        {
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            BodyPartRecord target = pawn.health.hediffSet.GetNotMissingParts()
                .Where(p => p.depth == BodyPartDepth.Outside)
                .RandomElementWithFallback(null);
            if (target != null)
            {
                pawn.TakeDamage(new DamageInfo(DamageDefOf.Cut, DamageAmount, 0f, -1f, billDoer, target));
            }

            if (IsViolationOnPawn(pawn, part, billDoer?.Faction))
            {
                ReportViolation(pawn, billDoer, pawn.HomeFaction, GoodwillImpact);
            }

            GameComponent_TraumaWatcher.Get()?.OnSurgeonOperated(billDoer, SurgeryOpKind.Experiment, pawn);
        }
    }
}
