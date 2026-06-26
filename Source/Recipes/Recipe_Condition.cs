using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Module D (Slice 2). Conditionnement par la terreur : monte le marqueur
    // Trauma_Conditioning de 0.34 par application ; a 3 applications (>= ~1.0), cristallise
    // le trait Trauma_Terrorized et retire le marqueur. Crase resistance/volonte si
    // prisonnier. Marque le chirurgien. Cible colons ET prisonniers.
    public class Recipe_Condition : Recipe_Surgery
    {
        private const float StepPerSession = 0.34f;
        private const float CrystallizeAt = 0.99f;
        private const int GoodwillImpact = -12;

        public override void ApplyOnPawn(
            Pawn pawn,
            BodyPartRecord part,
            Pawn billDoer,
            List<Thing> ingredients,
            Bill bill)
        {
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            if (pawn.IsPrisonerOfColony && pawn.guest != null)
            {
                pawn.guest.resistance = Mathf.Max(0f, pawn.guest.resistance - 2f);
                pawn.guest.will = Mathf.Max(0f, pawn.guest.will - 0.5f);
            }

            Hediff cond = pawn.health.hediffSet.GetFirstHediffOfDef(TraumaDefOf.Trauma_ConditioningProgress);
            if (cond == null)
            {
                cond = HediffMaker.MakeHediff(TraumaDefOf.Trauma_ConditioningProgress, pawn);
                cond.Severity = StepPerSession;
                pawn.health.AddHediff(cond);
            }
            else
            {
                cond.Severity += StepPerSession;
            }

            if (cond.Severity >= CrystallizeAt)
            {
                pawn.health.RemoveHediff(cond);
                if (pawn.story?.traits != null && !pawn.story.traits.HasTrait(TraumaDefOf.Trauma_Terrorized))
                {
                    pawn.story.traits.GainTrait(new Trait(TraumaDefOf.Trauma_Terrorized, 1, true));
                    Find.LetterStack.ReceiveLetter(
                        "Trauma_Terrorized_LetterLabel".Translate(pawn.LabelShortCap),
                        "Trauma_Terrorized_LetterText".Translate(pawn.LabelShortCap),
                        LetterDefOf.NegativeEvent, pawn);
                }
            }

            if (IsViolationOnPawn(pawn, part, billDoer?.Faction))
            {
                ReportViolation(pawn, billDoer, pawn.HomeFaction, GoodwillImpact);
            }

            GameComponent_TraumaWatcher.Get()?.OnSurgeonOperated(billDoer, SurgeryOpKind.Conditioning, pawn);
        }
    }
}
