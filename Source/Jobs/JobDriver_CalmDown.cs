using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Un psy tente de raisonner un colon en crise. Faible chance de base, modulee
    // par la competence sociale. Succes = sortie du mental break.
    public class JobDriver_CalmDown : JobDriver
    {
        private const TargetIndex TargetInd = TargetIndex.A;
        private const int AttemptDuration = 600;

        private Pawn Target => (Pawn)job.GetTarget(TargetInd).Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
            => pawn.Reserve(Target, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetInd);
            this.FailOn(() => !Target.InMentalState);

            yield return Toils_Goto.GotoThing(TargetInd, PathEndMode.Touch);

            Toil attempt = Toils_General.Wait(AttemptDuration, TargetInd);
            attempt.WithProgressBarToilDelay(TargetInd);
            attempt.activeSkill = () => SkillDefOf.Social;
            yield return attempt;

            // Toil a part et non finish action : une tentative interrompue ne doit ni
            // calmer la cible ni donner l'experience sociale.
            yield return Toils_General.Do(TryCalm);
        }

        private void TryCalm()
        {
            if (Target == null || !Target.InMentalState) return;

            float social = pawn.skills.GetSkill(SkillDefOf.Social).Level / 20f;
            float chance = Mathf.Clamp01(0.15f + 0.5f * social);

            TraitDef empath = DefDatabase<TraitDef>.GetNamedSilentFail("Trauma_Empath");
            if (empath != null && pawn.story?.traits?.HasTrait(empath) == true)
                chance = Mathf.Clamp01(chance + 0.15f);

            pawn.skills.Learn(SkillDefOf.Social, 200f);

            if (Rand.Chance(chance))
            {
                Target.MentalState.RecoverFromState();
                MoteMaker.ThrowText(Target.DrawPos, Target.Map, "Trauma_CalmSuccess".Translate(), Color.green);
            }
            else
            {
                MoteMaker.ThrowText(Target.DrawPos, Target.Map, "Trauma_CalmFailed".Translate(), Color.red);
            }
        }
    }
}
