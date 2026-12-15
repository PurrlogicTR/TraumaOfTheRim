using RimWorld;
using UnityEngine;
using Verse;
using TraumaOfTheRim.Core;

namespace TraumaOfTheRim
{
    // Coeur runtime du systeme de trauma passif : recuperation naturelle, soutien
    // social ponctuel et sequelle reservee aux recidives durablement graves.
    public class HediffComp_Trauma : HediffComp
    {
        private const int TicksPerDay = 60000;
        private const float HealRemovalThreshold = 0.001f;

        // DefName vanilla confirme (Data/Core/Defs/InspirationDefs/Inspirations.xml).
        private const string VirtueInspirationDefName = "Inspired_Creativity";

        // Chance qu'un trauma aigu severe non soigne degenere en dissociation au lieu
        // de cristalliser directement en trait. Cree une chaine de consequences
        // (un PTSD ignore peut virer dissociation, qui finit elle-meme par cristalliser).
        private const float DissociationDegenChance = 0.35f;

        private TraumaPolarity polarity;
        // Conserve pour charger les anciennes sauvegardes. La nouvelle boucle ne
        // cristallise plus selon l'age total de la condition.
        private int ticksRemaining;
        private bool initialized;
        private bool recurrenceEligible;
        private int severeTicks;
        private int supportedUntilTick;
        private int nextSocialSupportTick;
        private int nextTherapyTick;
        private Pawn supporter;
        private string causeKey;
        private bool entrenchedNoticeSent;
        private bool severeNoticeSent;

        public override void CompPostMake()
        {
            base.CompPostMake();

            float virtueChance = PersonalityModulation.VirtueChance(Pawn, TraumaMod.Settings.virtueChance);
            polarity = TraumaRoll.Resolve(virtueChance, new RimRandomSource());
            ticksRemaining = 0;
            initialized = true;
        }

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            bool stabilized = IsStabilized;
            TraumaStep step = IsInnate
                ? TraumaStep.Persist
                : TraumaProgression.Step(new TraumaState(ticksRemaining, stabilized));

            switch (step)
            {
                case TraumaStep.Heal:
                    float recoveryPerDay = TraumaRecoveryPolicy.RecoveryPerDay(IsSupported);
                    severityAdjustment -= recoveryPerDay * delta / TicksPerDay;
                    break;
                case TraumaStep.Persist:
                    break;
            }

            bool severe = parent.CurStageIndex >= 2;
            severeTicks = TraumaScarPolicy.AccumulateSevereTicks(
                severeTicks, recurrenceEligible && severe && !stabilized, delta);

            NotifyIfNeeded();

            if (TraumaScarPolicy.CanCrystallize(recurrenceEligible, severeTicks))
            {
                if (!TryDegenerateToDissociation())
                {
                    Crystallize();
                }
                Pawn.health.RemoveHediff(parent);
                return;
            }

            if (parent.Severity + severityAdjustment <= HealRemovalThreshold)
            {
                Pawn.health.RemoveHediff(parent);
            }
        }

        public void ConfigureEpisode(bool isRecurrence, string episodeCauseKey)
        {
            recurrenceEligible = isRecurrence;
            causeKey = episodeCauseKey;
            parent.Severity = TraumaRecoveryPolicy.InitialSeverity(parent.Severity, isRecurrence);
        }

        public void ApplyRepeatedShock(TraumaCauseFamily incomingFamily, string episodeCauseKey)
        {
            ConditionExtension ext = parent.def.GetModExtension<ConditionExtension>();
            bool compatible = ext != null
                && TraumaRecurrencePolicy.IsCompatible(ext.causeFamily, incomingFamily);
            if (causeKey.NullOrEmpty() || compatible)
            {
                causeKey = episodeCauseKey;
            }

            if (!recurrenceEligible
                && compatible)
            {
                recurrenceEligible = true;
                parent.Severity = TraumaRecoveryPolicy.InitialSeverity(parent.Severity, true);
            }

            parent.Severity += TraumaRecoveryPolicy.RepeatedShockSeverity(IsStabilized);
        }

        public bool TryGrantSocialSupport(Pawn from)
        {
            int now = Find.TickManager.TicksGame;
            if (IsInnate || from == null || now < nextSocialSupportTick) return false;

            supporter = from;
            supportedUntilTick = Mathf.Max(supportedUntilTick, now + TraumaRecoveryPolicy.SocialSupportTicks);
            nextSocialSupportTick = now + TraumaRecoveryPolicy.SocialSupportTicks;
            return true;
        }

        public bool CanReceiveTherapy
        {
            get
            {
                int now = Find.TickManager.TicksGame;
                return !IsInnate
                       && parent.Severity >= TraumaRecoveryPolicy.TherapyMinSeverity
                       && now >= nextTherapyTick;
            }
        }

        public void ApplyTherapy(Pawn therapist, float effectiveness)
        {
            int now = Find.TickManager.TicksGame;
            float relief = TraumaRecoveryPolicy.TherapyRelief * Mathf.Clamp(effectiveness, 0.75f, 1.5f);
            parent.Severity = Mathf.Max(0f, parent.Severity - relief);
            supporter = therapist;
            supportedUntilTick = Mathf.Max(supportedUntilTick, now + TraumaRecoveryPolicy.TherapySupportTicks);
            nextTherapyTick = now + TraumaRecoveryPolicy.TherapyCooldownTicks;

            if (parent.Severity <= HealRemovalThreshold)
            {
                Pawn.health.RemoveHediff(parent);
            }
        }

        public void GrantExternalResilience()
        {
            int now = Find.TickManager.TicksGame;
            supportedUntilTick = Mathf.Max(supportedUntilTick, now + TraumaRecoveryPolicy.TherapySupportTicks);
            parent.Severity = Mathf.Max(0f, parent.Severity - TraumaRecoveryPolicy.TherapyRelief);
            if (parent.Severity <= HealRemovalThreshold)
            {
                Pawn.health.RemoveHediff(parent);
            }
        }

        private void NotifyIfNeeded()
        {
            if (!entrenchedNoticeSent && parent.CurStageIndex >= 1)
            {
                entrenchedNoticeSent = true;
                Find.LetterStack.ReceiveLetter(
                    "Trauma_Letter_EntrenchedLabel".Translate(parent.LabelCap),
                    "Trauma_Letter_EntrenchedText".Translate(Pawn.LabelShortCap, parent.LabelCap),
                    LetterDefOf.NeutralEvent, new LookTargets(Pawn));
            }

            if (!severeNoticeSent && recurrenceEligible && parent.CurStageIndex >= 2)
            {
                severeNoticeSent = true;
                Find.LetterStack.ReceiveLetter(
                    "Trauma_Letter_SevereLabel".Translate(parent.LabelCap),
                    "Trauma_Letter_SevereText".Translate(Pawn.LabelShortCap, parent.LabelCap),
                    LetterDefOf.NegativeEvent, new LookTargets(Pawn));
            }
        }

        private void Crystallize()
        {
            if (Pawn.story?.traits == null)
            {
                return;
            }

            // Outcome data-driven : la ConditionExtension du HediffDef dit quel trait
            // (et quel degre) selon la polarite. Fallback = comportement historique
            // de Trauma_Acute (Trauma_Disposition +1 / -1) si aucune extension.
            ConditionExtension ext = parent.def.GetModExtension<ConditionExtension>();
            TraitDef traitDef;
            int degree;
            if (polarity == TraumaPolarity.Virtue)
            {
                traitDef = ext?.positiveTrait ?? TraumaDefOf.Trauma_Disposition;
                degree = ext?.positiveTrait != null ? ext.positiveDegree : 1;
            }
            else
            {
                traitDef = ext?.negativeTrait ?? TraumaDefOf.Trauma_Disposition;
                degree = ext?.negativeTrait != null ? ext.negativeDegree : -1;
            }

            if (traitDef != null && !Pawn.story.traits.HasTrait(traitDef))
            {
                Pawn.story.traits.GainTrait(new Trait(traitDef, degree, forced: true));
            }

            // Derive de personnalite (Module B) : la cristallisation forge durablement
            // la psyche (un arc visible : on en sort brise, ou trempe).
            GameComponent_TraumaWatcher.Get()?.OnCrystallized(Pawn, polarity == TraumaPolarity.Virtue);

            if (polarity == TraumaPolarity.Virtue)
            {
                TryTriggerVirtueInspiration();
            }
        }

        // Un trauma de Famille 1 (choc subi), parvenu au stade severe sans soin, peut
        // basculer en dissociation (Famille Derived) au lieu de cristalliser en trait.
        // Pilote en XML par ConditionExtension.canDegenerateToDissociation.
        private bool TryDegenerateToDissociation()
        {
            ConditionExtension ext = parent.def.GetModExtension<ConditionExtension>();
            if (ext == null || !ext.canDegenerateToDissociation) return false;
            if (parent.CurStageIndex < 2) return false;

            HediffDef dissoc = TraumaDefOf.Trauma_Dissociation;
            if (dissoc == null || Pawn.health.hediffSet.HasHediff(dissoc)) return false;
            if (!Rand.Chance(DissociationDegenChance)) return false;

            Hediff added = Pawn.health.AddHediff(dissoc);
            // Sans cet appel la dissociation n'est pas eligible a la cristallisation et perd sa cause.
            added?.TryGetComp<HediffComp_Trauma>()?.ConfigureEpisode(true, causeKey);
            return true;
        }

        // Pic d'inspiration defensif : SilentFail evite tout crash si le defName
        // venait a changer; TryStartInspiration retourne false sans rien casser si
        // une inspiration est deja en cours ou si elle ne peut pas s'appliquer.
        private void TryTriggerVirtueInspiration()
        {
            InspirationDef inspirationDef =
                DefDatabase<InspirationDef>.GetNamedSilentFail(VirtueInspirationDefName);
            if (inspirationDef == null)
            {
                return;
            }

            InspirationHandler handler = Pawn.mindState?.inspirationHandler;
            if (handler == null || handler.Inspired)
            {
                return;
            }

            handler.TryStartInspiration(inspirationDef);
        }

        public bool IsSupported => Find.TickManager.TicksGame < supportedUntilTick;
        public bool IsStabilized => Pawn.health.hediffSet.HasHediff(TraumaDefOf.Trauma_Hediff_Tranquil);

        // Lu a chaque tick d'intervalle du hediff : le Def ne change pas, on ne scanne
        // ses extensions qu'une fois. Non sauvegarde, recalcule apres chargement.
        private ConditionExtension conditionExt;
        private ConditionExtension ConditionExt => conditionExt ?? (conditionExt = parent.def.GetModExtension<ConditionExtension>());

        public bool IsInnate => ConditionExt?.causeFamily == TraumaCauseFamily.Innate;
        public bool IsRecurrence => recurrenceEligible;
        public Pawn Supporter => IsSupported ? supporter : null;
        public string CauseLabel => causeKey.NullOrEmpty() ? null : causeKey.Translate();
        public float DaysUntilCrystallize => recurrenceEligible
            ? Mathf.Max(0f, TraumaScarPolicy.RequiredSevereTicks - severeTicks) / TicksPerDay
            : -1f;
        public TraumaPolarity Polarity => polarity;

        // Hooks de debug (utilises par les DebugActions du dev mode).
        public string DebugSummary()
        {
            bool treated = IsStabilized;
            return $"polarity={polarity}, severity={parent.Severity:F2}, stage={parent.CurStageIndex} " +
                   $"({parent.CurStage?.label}), recurrence={recurrenceEligible}, " +
                   $"severeDays={severeTicks / 60000f:F1}, stabilized={treated}, supported={IsSupported}";
        }

        public void DebugForceCrystallize()
        {
            Crystallize();
            Pawn.health.RemoveHediff(parent);
        }

        // Force la voie de degenerescence (bypass stage/flag/Rand) : pose la
        // dissociation et retire le trauma courant. Sert a tester la chaine.
        public void DebugForceDegenerate()
        {
            HediffDef dissoc = TraumaDefOf.Trauma_Dissociation;
            if (dissoc == null || Pawn.health.hediffSet.HasHediff(dissoc)) return;

            Hediff added = Pawn.health.AddHediff(dissoc);
            added?.TryGetComp<HediffComp_Trauma>()?.ConfigureEpisode(true, causeKey);
            Pawn.health.RemoveHediff(parent);
        }

        // Periode blanche : a la disparition de la condition (guerison ou cristallisation),
        // on enregistre un cooldown pour empecher de la re-choper tout de suite.
        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();
            if (parent?.def != null && Pawn != null)
            {
                GameComponent_TraumaWatcher.Get()?.RegisterCooldown(Pawn, parent.def);
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref polarity, "polarity");
            Scribe_Values.Look(ref ticksRemaining, "ticksRemaining");
            Scribe_Values.Look(ref initialized, "initialized");
            Scribe_Values.Look(ref recurrenceEligible, "recurrenceEligible", false);
            Scribe_Values.Look(ref severeTicks, "severeTicks", 0);
            Scribe_Values.Look(ref supportedUntilTick, "supportedUntilTick", 0);
            Scribe_Values.Look(ref nextSocialSupportTick, "nextSocialSupportTick", 0);
            Scribe_Values.Look(ref nextTherapyTick, "nextTherapyTick", 0);
            Scribe_References.Look(ref supporter, "supporter");
            Scribe_Values.Look(ref causeKey, "causeKey");
            Scribe_Values.Look(ref entrenchedNoticeSent, "entrenchedNoticeSent", false);
            Scribe_Values.Look(ref severeNoticeSent, "severeNoticeSent", false);
        }
    }
}
