using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Module D : un gardien tabasse un prisonnier pour le faire plier. Coups reels (degats
    // contondants), casse resistance/volonte, chance de trauma, et endurcit le tabasseur
    // (Empathie -). Repete tant que le prisonnier est en mode Trauma_BeatInteraction.
    public class JobDriver_BeatPrisoner : JobDriver
    {
        private const TargetIndex PrisonerInd = TargetIndex.A;
        private const int BeatTicks = 420;            // ~7 s de passage a tabac
        private const int ExchangeInterval = 45;      // un echange de coups toutes les ~0.75 s
        private const float MinHealthFloor = 0.12f;   // on arrete de frapper sous ce seuil (anti-mort)
        private const float RetaliationChance = 0.45f; // le prisonnier se debat et riposte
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

            // Passage a tabac : echanges de coups repetes pendant toute la seance. Animation et
            // son de melee vanilla, le prisonnier se debat et riposte. FailOn Downed coupe la
            // seance s'il tombe (on ne tue pas par acharnement).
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
                // Premier coup au 1er tick, puis un echange toutes les ExchangeInterval ticks.
                if (beatTicksElapsed % ExchangeInterval == 0) ExchangeBlow(p);
                beatTicksElapsed++;
            };
            beat.AddFinishAction(ApplyOutcome);
            yield return beat;
        }

        // Un echange : le gardien frappe (coup contondant garanti + tentative de melee vanilla
        // pour l'anim/son/arme), puis le prisonnier riposte parfois sur le gardien.
        private void ExchangeBlow(Pawn p)
        {
            BodyPartRecord part = p.health.hediffSet.GetNotMissingParts()
                .Where(b => b.depth == BodyPartDepth.Outside)
                .RandomElementWithFallback(null);
            if (part != null)
            {
                p.TakeDamage(new DamageInfo(DamageDefOf.Blunt, Rand.Range(6f, 11f), 0f, -1f, pawn, part));
            }

            // Coup de melee vanilla : animation + son + degats d'arme si equipee. Le verbe gere
            // son propre cooldown, donc certains appels ne declenchent pas (rythme naturel).
            pawn.meleeVerbs?.TryMeleeAttack(p);

            // Le prisonnier se debat : vraie bagarre, il rend un coup au gardien.
            if (!p.Downed && Rand.Value < RetaliationChance)
            {
                p.meleeVerbs?.TryMeleeAttack(pawn);
            }
        }

        // Effets de fin de seance : casse resistance/volonte, chance de trauma, endurcit le
        // tabasseur, pose le cooldown anti-spam. S'applique meme si la seance a ete coupee.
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

        // Retombees sociales : la victime encaisse un mood et hait son tabasseur (opinion) ;
        // le tabasseur prend un petit malus, sauf nature endurcie (psychopathe/sadique geres
        // par nullifyingTraits), le sadique prenant a la place un petit bonus.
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
