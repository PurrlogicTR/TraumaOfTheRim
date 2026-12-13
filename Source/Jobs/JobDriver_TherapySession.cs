using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Une seance de therapie : le psy va voir le patient et l'aide.
    // Efficacite = competences MEDICAL x SOCIAL du psy, modulee par le bureau de psy
    // (Trauma_PsychDesk) s'il est adjacent. Effet : reduit la severite de la condition
    // la plus severe + memoire positive (remontee de moral).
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

            // Toil a part et non finish action : une finish action tourne aussi quand le job
            // est interrompu (patient a terre ou en crise, psy mobilise), et une seance
            // coupee soignait alors comme une seance complete.
            yield return Toils_General.Do(ApplyOutcome);
        }

        // Le psy = medical x social. 0..20 chacun -> facteur ~0.5 a 2.5, x bonus bureau.
        private float Effectiveness()
        {
            float social = pawn.skills.GetSkill(SkillDefOf.Social).Level / 20f;
            float medicine = pawn.skills.GetSkill(SkillDefOf.Medicine).Level / 20f;
            // Core mod : la therapie est a pleine efficacite de base (ancien bonus clinique integre).
            return (0.5f + social + medicine) * DeskFactor() * EmpathBonus(pawn) * 1.3f;
        }

        private static float EmpathBonus(Pawn p)
        {
            TraitDef empath = DefDatabase<TraitDef>.GetNamedSilentFail("Trauma_Empath");
            return empath != null && p.story?.traits?.HasTrait(empath) == true ? 1.3f : 1f;
        }

        // Le bureau de therapie est OBLIGATOIRE (cf. WorkGiver_DoTherapy). On prend la qualite
        // du MEILLEUR bureau de la map : la qualite du cabinet module l'efficacite de facon
        // fiable. (L'ancienne version exigeait l'adjacence du psy au meuble, quasi jamais
        // satisfaite puisque la seance se fait au chevet du patient -> bonus mort.)
        private float DeskFactor()
        {
            Map map = pawn.Map;
            if (map == null) return 1f;
            ThingDef deskDef = DefDatabase<ThingDef>.GetNamedSilentFail("Trauma_PsychDesk");
            if (deskDef == null) return 1f;

            float best = 1f;
            foreach (Thing t in map.listerThings.ThingsOfDef(deskDef))
            {
                float f = t.GetStatValue(TraumaDefOf.Trauma_TherapyEffectivenessFactor);
                if (f > best) best = f;
            }
            return best;
        }

        private void ApplyOutcome()
        {
            // Soulager la condition eligible la plus severe et poser plusieurs jours
            // de soutien. Le cooldown empeche les seances en boucle.
            Hediff worst = Patient.health?.hediffSet?.hediffs?
                .Where(h => h.TryGetComp<HediffComp_Trauma>()?.CanReceiveTherapy == true)
                .OrderByDescending(h => h.Severity)
                .FirstOrDefault();
            if (worst == null) return;

            worst.TryGetComp<HediffComp_Trauma>()?.ApplyTherapy(pawn, Effectiveness());

            // Moral : memoire positive (la therapie remonte le moral).
            Patient.needs?.mood?.thoughts?.memories?.TryGainMemory(TraumaDefOf.Trauma_HadTherapy);

            pawn.skills.Learn(SkillDefOf.Social, 150f);
            pawn.skills.Learn(SkillDefOf.Medicine, 60f);

            // Une seance reussie reconsolide un peu le patient (Module B).
            GameComponent_TraumaWatcher.Get()?.OnTherapy(Patient);

            // Soigner rachete un peu la compassion du therapeute (lien Mad Scientist).
            GameComponent_TraumaWatcher.Get()?.DriftFacet(pawn, TraumaPsycheDefOf.Psyche_Facet_Compassion, 0.01f);

            // Le therapeute tire une vraie satisfaction d'avoir aide quelqu'un.
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(TraumaDefOf.Trauma_Thought_DidTherapy);
        }
    }
}
