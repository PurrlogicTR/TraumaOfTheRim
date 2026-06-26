using RimWorld;
using UnityEngine;
using Verse;
using TraumaOfTheRim.Core;

namespace TraumaOfTheRim
{
    // Coeur runtime du systeme de trauma.
    // - A la creation : tire la polarite (logique pure + RNG du jeu) et arme un timer.
    // - A chaque intervalle de tick : decremente le timer, lit l'etat de traitement
    //   (presence du hediff de la drogue Tranquil), et fait avancer la machine d'etat pure.
    //   Heal fait redescendre la severity (le hediff finit par disparaitre).
    //   Crystallize fige le trauma en trait permanent puis retire le hediff aigu.
    public class HediffComp_Trauma : HediffComp
    {
        // 60000 ticks = 1 jour de jeu.
        private const int TicksPerDay = 60000;

        // Vitesse de descente de severity par tick sous traitement.
        private const float HealSeverityPerTick = 0.0005f;

        // Seuil sous lequel on considere le hediff "gueri" et on le retire.
        private const float HealRemovalThreshold = 0.001f;

        // DefName vanilla confirme (Data/Core/Defs/InspirationDefs/Inspirations.xml).
        private const string VirtueInspirationDefName = "Inspired_Creativity";

        // Chance qu'un trauma aigu severe non soigne degenere en dissociation au lieu
        // de cristalliser directement en trait. Cree une chaine de consequences
        // (un PTSD ignore peut virer dissociation, qui finit elle-meme par cristalliser).
        private const float DissociationDegenChance = 0.35f;

        private TraumaPolarity polarity;
        private int ticksRemaining;
        private bool initialized;

        public HediffCompProperties_Trauma Props => (HediffCompProperties_Trauma)props;

        public override void CompPostMake()
        {
            base.CompPostMake();

            // Biais de personnalite (Module B) : un colon solide et lumineux a de
            // vraies chances de cristalliser en vertu. Null-safe (pas de game/profil
            // pendant la generation du monde -> chance de base).
            PersonalityProfile prof = GameComponent_TraumaWatcher.Get()?.GetProfile(Pawn);
            float virtueChance = PersonalityModulation.VirtueChance(prof, TraumaMod.Settings.virtueChance);
            polarity = TraumaRoll.Resolve(virtueChance, new RimRandomSource());
            // Rythme par condition (props) sinon reglage global.
            float days = Props.daysToCrystallize > 0f ? Props.daysToCrystallize : TraumaMod.Settings.crystallizeDays;
            ticksRemaining = Mathf.RoundToInt(days * TicksPerDay);
            initialized = true;
        }

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            ticksRemaining -= delta;

            bool underTreatment = Pawn.health.hediffSet.HasHediff(TraumaDefOf.Trauma_Hediff_Tranquil);
            TraumaStep step = TraumaProgression.Step(new TraumaState(ticksRemaining, underTreatment));

            switch (step)
            {
                case TraumaStep.Heal:
                    severityAdjustment -= HealSeverityPerTick * delta;
                    if (parent.Severity <= HealRemovalThreshold)
                    {
                        Pawn.health.RemoveHediff(parent);
                    }
                    break;

                case TraumaStep.Crystallize:
                    // Une voie alternative : degenerer en dissociation plutot que cristalliser.
                    if (TryDegenerateToDissociation())
                    {
                        Pawn.health.RemoveHediff(parent);
                        return;
                    }
                    Crystallize();
                    Pawn.health.RemoveHediff(parent);
                    return;

                case TraumaStep.Persist:
                    break;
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

            Pawn.health.AddHediff(dissoc);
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

        // Lu par l'onglet Psyche (ITab).
        public float DaysUntilCrystallize => ticksRemaining / (float)TicksPerDay;
        public TraumaPolarity Polarity => polarity;

        // Hooks de debug (utilises par les DebugActions du dev mode).
        public string DebugSummary()
        {
            bool treated = Pawn.health.hediffSet.HasHediff(TraumaDefOf.Trauma_Hediff_Tranquil);
            return $"polarity={polarity}, severity={parent.Severity:F2}, stage={parent.CurStageIndex} " +
                   $"({parent.CurStage?.label}), ticksLeft={ticksRemaining} (~{ticksRemaining / 60000f:F1}d), treated={treated}";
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

            Pawn.health.AddHediff(dissoc);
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
        }
    }
}
