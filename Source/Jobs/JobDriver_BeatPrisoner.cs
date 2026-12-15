using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    public class JobDriver_BeatPrisoner : JobDriver
    {
        private const TargetIndex PrisonerInd = TargetIndex.A;
        private const int BeatTicks = 420;
        private const int ExchangeInterval = 45;
        private const float MinHealthFloor = 0.12f;   // on arrete de frapper sous ce seuil (anti-mort)
        private const float RetaliationChance = 0.45f;
        private const float ResistanceDrop = 1.0f;
        private const float WillDrop = 0.2f;
        private const float TraumaChance = 0.2f;
        private const float BeaterEmpathyDrift = -0.03f;

        private int beatTicksElapsed;

        private Pawn Prisoner => (Pawn)job.GetTarget(PrisonerInd).Thing;

        public override void ExposeData()
        {
            base.ExposeData();
            // Sans lui, une sauvegarde en pleine seance relancait le rythme des echanges a zero.
            Scribe_Values.Look(ref beatTicksElapsed, "beatTicksElapsed", 0);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
            => pawn.Reserve(Prisoner, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(PrisonerInd);
            this.FailOn(() => Prisoner == null || !Prisoner.IsPrisonerOfColony
                || Prisoner.Downed || !Prisoner.Awake()
                || Prisoner.guest?.ExclusiveInteractionMode != TraumaDefOf.Trauma_BeatInteraction);

            yield return Toils_Goto.GotoThing(PrisonerInd, PathEndMode.Touch);

            // FailOn Downed coupe la seance s'il tombe : pas d'acharnement.
            Toil beat = Toils_General.Wait(BeatTicks, PrisonerInd);
            beat.WithProgressBarToilDelay(PrisonerInd);
            beat.activeSkill = () => SkillDefOf.Melee;
            beat.handlingFacing = true;
            beat.tickAction = () =>
            {
                Pawn p = Prisoner;
                if (p == null || p.Dead || p.Downed) return;
                pawn.rotationTracker.FaceTarget(p);
                if (p.health.summaryHealth.SummaryHealthPercent < MinHealthFloor) return;
                if (beatTicksElapsed % ExchangeInterval == 0) ExchangeBlow(p);
                beatTicksElapsed++;
            };
            beat.AddFinishAction(ApplyOutcome);
            yield return beat;
        }

        private void ExchangeBlow(Pawn p)
        {
            BodyPartRecord part = p.health.hediffSet.GetNotMissingParts()
                .Where(b => b.depth == BodyPartDepth.Outside)
                .RandomElementWithFallback(null);
            if (part != null)
            {
                p.TakeDamage(new DamageInfo(DamageDefOf.Blunt, Rand.Range(6f, 11f), 0f, -1f, pawn, part));
            }

            // Le verbe gere son propre cooldown : certains appels ne frappent pas.
            pawn.meleeVerbs?.TryMeleeAttack(p);

            if (!p.Downed && Rand.Value < RetaliationChance)
            {
                p.meleeVerbs?.TryMeleeAttack(pawn);
            }
        }

        // S'applique meme si la seance a ete coupee.
        private void ApplyOutcome()
        {
            Pawn p = Prisoner;
            if (p == null || p.Dead) return;

            if (p.guest != null)
            {
                p.guest.resistance = Mathf.Max(0f, p.guest.resistance - ResistanceDrop);
                p.guest.will = Mathf.Max(0f, p.guest.will - WillDrop);
            }

            TraumaTriggers.TryTriggerFamily(p, TraumaCauseFamily.AcuteShock, TraumaChance, "Trauma_Cause_NearDeath");

            GameComponent_TraumaWatcher.Get()?.DriftFacet(pawn, TraumaPsycheDefOf.Psyche_Facet_Compassion, BeaterEmpathyDrift);

            ApplySocialFallout(p);

            if (TraumaDefOf.Trauma_RecentlyBeaten != null
                && !p.health.hediffSet.HasHediff(TraumaDefOf.Trauma_RecentlyBeaten))
            {
                p.health.AddHediff(TraumaDefOf.Trauma_RecentlyBeaten);
            }
        }

        // Psychopathe et sadique sont geres par nullifyingTraits en XML.
        private void ApplySocialFallout(Pawn victim)
        {
            var vMem = victim.needs?.mood?.thoughts?.memories;
            if (vMem != null)
            {
                if (TraumaDefOf.Trauma_Thought_WasBeaten != null) vMem.TryGainMemory(TraumaDefOf.Trauma_Thought_WasBeaten);
                if (TraumaDefOf.Trauma_Thought_BeatenBy != null) vMem.TryGainMemory(TraumaDefOf.Trauma_Thought_BeatenBy, pawn);
            }

            var bMem = pawn.needs?.mood?.thoughts?.memories;
            if (bMem != null)
            {
                if (TraumaDefOf.Trauma_Thought_BeatSomeone != null) bMem.TryGainMemory(TraumaDefOf.Trauma_Thought_BeatSomeone);
                if (TraumaDefOf.Trauma_Thought_EnjoyedBeating != null
                    && pawn.story?.traits?.HasTrait(TraitDefOf.Bloodlust) == true)
                {
                    bMem.TryGainMemory(TraumaDefOf.Trauma_Thought_EnjoyedBeating);
                }
            }
        }
    }
}
