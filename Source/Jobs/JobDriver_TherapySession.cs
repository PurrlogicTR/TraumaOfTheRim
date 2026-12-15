using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    public class JobDriver_TherapySession : JobDriver
    {
        private const TargetIndex PatientInd = TargetIndex.A;
        private const int BaseDuration = 2500;

        private Pawn Patient => (Pawn)job.GetTarget(PatientInd).Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
            => pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(PatientInd);
            this.FailOnDowned(PatientInd);
            this.FailOnMentalState(PatientInd);

            yield return Toils_Goto.GotoThing(PatientInd, PathEndMode.Touch);

            int duration = Mathf.Max(400, (int)(BaseDuration / Mathf.Clamp(Effectiveness(), 0.4f, 3f)));
            Toil session = Toils_General.Wait(duration, PatientInd);
            session.WithProgressBarToilDelay(PatientInd);
            session.activeSkill = () => SkillDefOf.Social;
            yield return session;

            // Toil a part : une finish action tourne aussi a l'interruption, et une seance
            // coupee soignait comme une seance complete.
            yield return Toils_General.Do(ApplyOutcome);
        }

        private float Effectiveness()
        {
            float social = pawn.skills.GetSkill(SkillDefOf.Social).Level / 20f;
            float medicine = pawn.skills.GetSkill(SkillDefOf.Medicine).Level / 20f;
            // 1.3 : ancien bonus clinique integre au core.
            return (0.5f + social + medicine) * DeskFactor() * EmpathBonus(pawn) * 1.3f;
        }

        private static float EmpathBonus(Pawn p)
        {
            TraitDef empath = TraumaDefOf.Trauma_Empath;
            return empath != null && p.story?.traits?.HasTrait(empath) == true ? 1.3f : 1f;
        }

        // Meilleur bureau de la map, pas l'adjacent : la seance a lieu au chevet du patient.
        private float DeskFactor()
        {
            Map map = pawn.Map;
            if (map == null) return 1f;

            float best = 1f;
            foreach (Thing t in map.listerThings.ThingsOfDef(TraumaDefOf.Trauma_PsychDesk))
            {
                float f = t.GetStatValue(TraumaDefOf.Trauma_TherapyEffectivenessFactor);
                if (f > best) best = f;
            }
            return best;
        }

        private void ApplyOutcome()
        {
            Hediff worst = Patient.health?.hediffSet?.hediffs?
                .Where(h => h.TryGetComp<HediffComp_Trauma>()?.CanReceiveTherapy == true)
                .OrderByDescending(h => h.Severity)
                .FirstOrDefault();
            if (worst == null) return;

            worst.TryGetComp<HediffComp_Trauma>()?.ApplyTherapy(pawn, Effectiveness());

            Patient.needs?.mood?.thoughts?.memories?.TryGainMemory(TraumaDefOf.Trauma_HadTherapy);

            pawn.skills.Learn(SkillDefOf.Social, 150f);
            pawn.skills.Learn(SkillDefOf.Medicine, 60f);

            GameComponent_TraumaWatcher.Get()?.OnTherapy(Patient);

            GameComponent_TraumaWatcher.Get()?.DriftFacet(pawn, TraumaPsycheDefOf.Psyche_Facet_Compassion, 0.01f);

            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(TraumaDefOf.Trauma_Thought_DidTherapy);
        }
    }
}
