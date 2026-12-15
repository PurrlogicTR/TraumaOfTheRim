using System.Collections.Generic;
using System.Linq;
using Psyche;
using RimWorld;
using TraumaOfTheRim.Core;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Jauges en jours de pression cumulee.
    public class GaugeSet : IExposable
    {
        public float misery;
        public float stress;
        public float social;

        public void ExposeData()
        {
            Scribe_Values.Look(ref misery, "misery", 0f);
            Scribe_Values.Look(ref stress, "stress", 0f);
            Scribe_Values.Look(ref social, "social", 0f);
        }
    }

    public class TraumaCooldown : IExposable
    {
        public Pawn pawn;
        public HediffDef def;
        public int expireTick;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref expireTick, "expireTick", 0);
        }
    }

    // Moteur d'accumulation chronique et registre des periodes blanches.
    public class GameComponent_TraumaWatcher : GameComponent
    {
        private const int TickInterval = 2500;            // ~1 heure de jeu
        private const float MiseryMoodCeiling = 0.30f;
        private const float RestLowCeiling = 0.28f;
        private const float FoodLowCeiling = 0.28f;
        private const int StrongNegativeOpinion = -50;
        private const int StrongNegativeCount = 2;
        private const int AllyOpinion = 20;
        private const float RecoverFactor = 0.5f;
        private const float CappedAccumulationFactor = 0.25f;
        private const float MentalBreakStressDays = 1.5f;
        private const int RefractoryTicks = 8 * 60000;

        private const float DriftEmergeGrounding = -0.05f;
        private const float DriftEmergeAnxiety = 0.04f;
        private const float DriftEmergeMiseryEsteem = -0.03f;
        private const float DriftEmergeSocialTrust = -0.04f;
        private const float DriftEmergeStressVolatility = 0.03f;
        private const float DriftCrystAfflEsteem = -0.10f;
        private const float DriftCrystAfflTrust = -0.06f;
        private const float DriftCrystAfflAnxiety = 0.05f;
        private const float DriftCrystVirtueEsteem = 0.10f;
        private const float DriftCrystVirtueGrounding = 0.06f;
        private const float DriftCrystVirtueAnxiety = -0.06f;
        private const float DriftMentalBreakVolatility = 0.04f;
        private const float DriftTherapyEsteem = 0.03f;
        private const float DriftTherapyGrounding = 0.03f;

        private static readonly float DayStep = TickInterval / 60000f;

        private Dictionary<Pawn, GaugeSet> gauges = new Dictionary<Pawn, GaugeSet>();
        private List<Pawn> gaugeKeysWork;
        private List<GaugeSet> gaugeValuesWork;
        private List<TraumaCooldown> cooldowns = new List<TraumaCooldown>();

        // Etat de gameplay, pas une facette : vit ici, hors du Core Psyche neutre.
        private Dictionary<Pawn, int> surgeonOps = new Dictionary<Pawn, int>();
        private List<Pawn> surgeonKeysWork;
        private List<int> surgeonValuesWork;

        // Seule une recidive de la meme famille peut laisser une sequelle durable.
        private Dictionary<Pawn, int> experiencedFamilyMasks = new Dictionary<Pawn, int>();
        private List<Pawn> familyMaskKeysWork;
        private List<int> familyMaskValuesWork;

        private static Dictionary<AccumulationGauge, List<HediffDef>> conditionsByGauge;

        // Reassigne a chaque nouvelle partie : jamais d'instance perimee.
        private static GameComponent_TraumaWatcher cached;

        public GameComponent_TraumaWatcher(Game game) { cached = this; }

        public static GameComponent_TraumaWatcher Get() =>
            cached ?? (cached = Current.Game?.GetComponent<GameComponent_TraumaWatcher>());

        public override void GameComponentTick()
        {
            if (Find.TickManager.TicksGame % TickInterval != 0) return;

            CleanupStale();
            // Snapshot : la liste de PawnsFinder est partagee et regeneree.
            foreach (Pawn p in PawnsFinder.AllMaps_FreeColonistsSpawned.ToList())
            {
                UpdatePawn(p);
            }
        }

        private void UpdatePawn(Pawn p)
        {
            if (p == null) return;
            // Sans cette garde, la jauge d'un enfant plafonnait au seuil et la condition
            // tombait au premier passage horaire apres l'age adulte.
            if (!TraumaTriggers.IsEligible(p))
            {
                gauges.Remove(p);
                return;
            }
            if (p.needs?.mood == null) return;

            if (!gauges.TryGetValue(p, out GaugeSet g))
            {
                g = new GaugeSet();
                gauges[p] = g;
            }

            // CompPsyche se seed au premier acces, par thingIDNumber (sur en multijoueur).

            float factor = TraumaTriggers.CountAcquiredConditions(p) >= 1 ? CappedAccumulationFactor : 1f;

            float mood = p.needs.mood.CurLevelPercentage;
            Integrate(ref g.misery, mood < MiseryMoodCeiling, factor);
            Integrate(ref g.stress, HasLowVitalNeeds(p), factor);
            Integrate(ref g.social, IsSociallyStrained(p), factor);

            TryEmerge(p, AccumulationGauge.Misery, ref g.misery, "Trauma_Cause_Misery");
            TryEmerge(p, AccumulationGauge.Stress, ref g.stress, "Trauma_Cause_Stress");
            TryEmerge(p, AccumulationGauge.Social, ref g.social, "Trauma_Cause_Social");

            MaybeMadScienceBreak(p);
        }

        private static void Integrate(ref float gauge, bool pressure, float factor)
        {
            if (pressure) gauge += DayStep * factor;
            else gauge = Mathf.Max(0f, gauge - DayStep * RecoverFactor);
        }

        private static bool HasLowVitalNeeds(Pawn p)
        {
            bool restLow = p.needs.rest != null && p.needs.rest.CurLevel < RestLowCeiling;
            bool foodLow = p.needs.food != null && p.needs.food.CurLevel < FoodLowCeiling;
            return restLow || foodLow;
        }

        // Le ratio ennemis/amis ne scale pas avec la colonie : un colon bien entoure
        // ne devient pas parano avec 2-3 ennemis.
        private static bool IsSociallyStrained(Pawn p)
        {
            if (p.relations == null || p.Map?.mapPawns == null) return false;

            int toxic = 0;
            int allies = 0;
            foreach (Pawn o in p.Map.mapPawns.FreeColonistsSpawned)
            {
                if (o == p) continue;
                int opinion = p.relations.OpinionOf(o);
                if (opinion <= StrongNegativeOpinion) toxic++;
                else if (opinion >= AllyOpinion) allies++;
            }
            return toxic >= StrongNegativeCount && toxic > allies;
        }

        private void TryEmerge(Pawn p, AccumulationGauge gauge, ref float value, string causeKey)
        {
            HediffDef cond = PickCondition(gauge, p);
            if (cond == null) return;

            ConditionExtension ext = cond.GetModExtension<ConditionExtension>();
            float threshold = ext != null ? ext.accumulationThreshold : 7f;
            threshold *= PersonalityModulation.AccumulationThresholdFactor(p, gauge);
            if (value < threshold) return;

            if (TraumaTriggers.ApplyCondition(p, cond, causeKey))
            {
                value = 0f;
            }
            else
            {
                value = threshold;
            }
        }

        public void BumpStress(Pawn p)
        {
            if (!TraumaTriggers.IsEligible(p)) return;
            if (!gauges.TryGetValue(p, out GaugeSet g))
            {
                g = new GaugeSet();
                gauges[p] = g;
            }
            g.stress += MentalBreakStressDays;
        }

        public void DriftFacet(Pawn p, PsycheFacetDef facet, float delta)
        {
            if (facet == null || delta == 0f) return;
            // IsSubject porte le gate complet : pas de derive sur les enfants ni les non-colons.
            if (!PersonalityModulation.IsSubject(p)) return;
            p.Mutate(facet, delta, correlated: true);
        }

        public void OnConditionEmerged(Pawn p, HediffDef def)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return;
            DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Grounding, DriftEmergeGrounding);
            DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Anxiety, DriftEmergeAnxiety);

            AccumulationGauge gauge = def?.GetModExtension<ConditionExtension>()?.gauge ?? AccumulationGauge.None;
            switch (gauge)
            {
                case AccumulationGauge.Misery:
                    DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_SelfEsteem, DriftEmergeMiseryEsteem); break;
                case AccumulationGauge.Social:
                    DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Trust, DriftEmergeSocialTrust); break;
                case AccumulationGauge.Stress:
                    DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Volatility, DriftEmergeStressVolatility); break;
            }
        }

        public void OnCrystallized(Pawn p, bool virtue)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return;
            if (virtue)
            {
                DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_SelfEsteem, DriftCrystVirtueEsteem);
                DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Grounding, DriftCrystVirtueGrounding);
                DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Anxiety, DriftCrystVirtueAnxiety);
            }
            else
            {
                DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_SelfEsteem, DriftCrystAfflEsteem);
                DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Trust, DriftCrystAfflTrust);
                DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Anxiety, DriftCrystAfflAnxiety);
            }
        }

        public void OnMentalBreak(Pawn p) =>
            DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Volatility, DriftMentalBreakVolatility);

        public void OnTherapy(Pawn p)
        {
            DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_SelfEsteem, DriftTherapyEsteem);
            DriftFacet(p, TraumaPsycheDefOf.Psyche_Facet_Grounding, DriftTherapyGrounding);
        }

        public bool RegisterEpisode(Pawn p, TraumaCauseFamily family)
        {
            if (p == null || family == TraumaCauseFamily.Innate) return false;

            int bit = 1 << (int)family;
            experiencedFamilyMasks.TryGetValue(p, out int mask);
            bool recurrence = (mask & bit) != 0;
            experiencedFamilyMasks[p] = mask | bit;
            return recurrence;
        }

        // API lue par reflexion par Purpose of the Rim : garder la signature.
        public void GrantExternalResilience(Pawn p)
        {
            HediffComp_Trauma comp = ActiveAcquiredCondition(p)?.TryGetComp<HediffComp_Trauma>();
            if (comp == null) return;

            comp.GrantExternalResilience();
            OnTherapy(p);
        }

        // API lue par reflexion par Purpose of the Rim : garder la signature.
        // L'anxiete n'emerge qu'au passage horaire suivant.
        public void AddExternalStress(Pawn p, float stressAmount)
        {
            float days = TraumaExternalStressPolicy.ClampDays(stressAmount);
            if (days <= 0f || !TraumaTriggers.IsEligible(p)) return;

            if (!gauges.TryGetValue(p, out GaugeSet g))
            {
                g = new GaugeSet();
                gauges[p] = g;
            }
            g.stress += days;
        }

        private static Hediff ActiveAcquiredCondition(Pawn p)
        {
            List<Hediff> hediffs = p?.health?.hediffSet?.hediffs;
            if (hediffs == null) return null;

            for (int i = 0; i < hediffs.Count; i++)
            {
                ConditionExtension ext = hediffs[i].def.GetModExtension<ConditionExtension>();
                if (ext != null && ext.causeFamily != TraumaCauseFamily.Innate)
                    return hediffs[i];
            }
            return null;
        }

        public int GetSurgeonOps(Pawn p) =>
            p != null && surgeonOps.TryGetValue(p, out int ops) ? ops : 0;

        public void OnSurgeonOperated(Pawn surgeon, SurgeryOpKind kind, Pawn patient = null)
        {
            if (!PersonalityModulation.IsSubject(surgeon)) return;

            surgeonOps.TryGetValue(surgeon, out int ops);
            int before = MadScience.DegreeForOps(ops);
            ops += MadScience.Corruption(kind);
            surgeonOps[surgeon] = ops;
            int after = MadScience.DegreeForOps(ops);

            DriftFacet(surgeon, TraumaPsycheDefOf.Psyche_Facet_Compassion, MadScience.EmpathyDelta(kind));

            if (after > before) ApplyMadScienceDegree(surgeon, after);

            ApplyOperationMoods(surgeon, patient, kind);
        }

        private void ApplyOperationMoods(Pawn surgeon, Pawn patient, SurgeryOpKind kind)
        {
            bool stillFeelsIt = surgeon.Node(TraumaPsycheDefOf.Psyche_Node_Compassion) > MadScience.BrutalGuiltFloor;
            switch (kind)
            {
                case SurgeryOpKind.Conditioning:
                    TryMemory(patient, TraumaDefOf.Trauma_Thought_WasInterrogated);
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidInterrogation);
                    break;
                case SurgeryOpKind.NeuralImplant:
                    TryMemory(patient, TraumaDefOf.Trauma_Thought_GotImplant);
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidImplant);
                    break;
                case SurgeryOpKind.Lobotomy:
                case SurgeryOpKind.Vivisection:
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidInterrogation);
                    break;
                case SurgeryOpKind.Mutilation:
                    TryMemory(patient, TraumaDefOf.Trauma_Thought_WasInterrogated);
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidInterrogation);
                    break;
                case SurgeryOpKind.Experiment:
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidImplant);
                    break;
            }
        }

        private static void TryMemory(Pawn p, ThoughtDef def)
        {
            if (def == null || p?.needs?.mood?.thoughts?.memories == null) return;
            p.needs.mood.thoughts.memories.TryGainMemory(def);
        }

        private static void ApplyMadScienceDegree(Pawn p, int degree)
        {
            TraitDef def = TraumaDefOf.Trauma_MadScience;
            if (def == null || p.story?.traits == null) return;

            Trait existing = p.story.traits.GetTrait(def);
            if (existing != null)
            {
                if (existing.Degree >= degree) return;
                p.story.traits.RemoveTrait(existing);
            }
            p.story.traits.GainTrait(new Trait(def, degree, true));

            Find.LetterStack.ReceiveLetter(
                "Trauma_MadScience_LetterLabel".Translate(p.LabelShortCap),
                "Trauma_MadScience_LetterText".Translate(p.LabelShortCap),
                LetterDefOf.NeutralEvent, p);
        }

        // Volontairement leger : ne pas punir le joueur qui joue l'arc.
        private static void MaybeMadScienceBreak(Pawn p)
        {
            if (!TraumaMod.Settings.enablePersonality) return;
            TraitDef def = TraumaDefOf.Trauma_MadScience;
            if (def == null || p.story?.traits == null) return;

            Trait t = p.story.traits.GetTrait(def);
            if (t == null || t.Degree < 3) return;
            if (p.MentalStateDef != null) return;
            if (!Rand.Chance(MadScience.Tier3BreakChancePerCheck)) return;

            MentalStateDef state = DefDatabase<MentalStateDef>.GetNamedSilentFail("Wander_Sad")
                ?? DefDatabase<MentalStateDef>.GetNamedSilentFail("Wander_OwnRoom");
            if (state == null) return;

            p.mindState?.mentalStateHandler?.TryStartMentalState(
                state, "Trauma_MadScience_BreakReason".Translate(p.LabelShortCap));
        }

        public void RegisterCooldown(Pawn p, HediffDef def)
        {
            if (p == null || def == null) return;
            int expire = Find.TickManager.TicksGame + RefractoryTicks;

            TraumaCooldown existing = cooldowns.FirstOrDefault(c => c.pawn == p && c.def == def);
            if (existing != null) existing.expireTick = expire;
            else cooldowns.Add(new TraumaCooldown { pawn = p, def = def, expireTick = expire });
        }

        public bool IsOnCooldown(Pawn p, HediffDef def)
        {
            int now = Find.TickManager.TicksGame;
            return cooldowns.Any(c => c.pawn == p && c.def == def && c.expireTick > now);
        }

        public float HighestPressure01(Pawn p)
        {
            if (p == null || !gauges.TryGetValue(p, out GaugeSet g)) return 0f;
            float m = Normalized(AccumulationGauge.Misery, g.misery);
            float s = Normalized(AccumulationGauge.Stress, g.stress);
            float so = Normalized(AccumulationGauge.Social, g.social);
            return Mathf.Clamp01(Mathf.Max(m, Mathf.Max(s, so)));
        }

        public string PressureReport(Pawn p)
        {
            if (p == null || !gauges.TryGetValue(p, out GaugeSet g)) return null;
            return "Trauma_Need_Stability_Breakdown".Translate(
                Normalized(AccumulationGauge.Misery, g.misery).ToStringPercent(),
                Normalized(AccumulationGauge.Stress, g.stress).ToStringPercent(),
                Normalized(AccumulationGauge.Social, g.social).ToStringPercent());
        }

        private static float Normalized(AccumulationGauge gauge, float value) =>
            Mathf.Clamp01(value / Mathf.Max(0.01f, ThresholdFor(gauge)));

        private static float ThresholdFor(AccumulationGauge gauge)
        {
            if (conditionsByGauge == null) BuildGaugeMap();
            if (conditionsByGauge.TryGetValue(gauge, out List<HediffDef> list) && list.Count > 0)
            {
                ConditionExtension ext = list[0].GetModExtension<ConditionExtension>();
                return ext != null ? ext.accumulationThreshold : 7f;
            }
            return 7f;
        }

        private static HediffDef PickCondition(AccumulationGauge gauge, Pawn p)
        {
            if (conditionsByGauge == null) BuildGaugeMap();
            if (!conditionsByGauge.TryGetValue(gauge, out List<HediffDef> list) || list.Count == 0) return null;
            // Exclut les conditions deja portees : sinon l'emergence est gachee et la jauge reste au seuil.
            List<HediffDef> avail = list.Where(d => !p.health.hediffSet.HasHediff(d)).ToList();
            return avail.Count > 0 ? avail.RandomElement() : null;
        }

        private static void BuildGaugeMap()
        {
            conditionsByGauge = new Dictionary<AccumulationGauge, List<HediffDef>>();
            foreach (HediffDef d in DefDatabase<HediffDef>.AllDefsListForReading)
            {
                ConditionExtension ext = d.GetModExtension<ConditionExtension>();
                if (ext == null || ext.gauge == AccumulationGauge.None) continue;
                if (!conditionsByGauge.TryGetValue(ext.gauge, out List<HediffDef> list))
                {
                    list = new List<HediffDef>();
                    conditionsByGauge[ext.gauge] = list;
                }
                list.Add(d);
            }
        }

        private void CleanupStale()
        {
            int now = Find.TickManager.TicksGame;
            List<Pawn> stale = gauges.Keys
                .Where(p => p == null || p.Dead || p.Discarded || !p.Spawned)
                .ToList();
            foreach (Pawn p in stale) gauges.Remove(p);

            cooldowns.RemoveAll(c => c.pawn == null || c.pawn.Discarded || c.expireTick <= now);

            // Le compteur chirurgien survit aux transitions de map : purge seulement a la mort.
            List<Pawn> staleSurgeons = surgeonOps.Keys
                .Where(p => p == null || p.Dead || p.Discarded)
                .ToList();
            foreach (Pawn p in staleSurgeons) surgeonOps.Remove(p);

            List<Pawn> staleHistories = experiencedFamilyMasks.Keys
                .Where(p => p == null || p.Dead || p.Discarded)
                .ToList();
            foreach (Pawn p in staleHistories) experiencedFamilyMasks.Remove(p);
        }

        // Un pion detruit s'ecrit "null" : garde en cle, il ferait loguer
        // "Null key while loading dictionary" au chargement.
        private static void RemoveDestroyedKeys<T>(Dictionary<Pawn, T> dict)
        {
            List<Pawn> destroyed = dict.Keys.Where(p => p.Destroyed).ToList();
            foreach (Pawn p in destroyed) dict.Remove(p);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                RemoveDestroyedKeys(gauges);
                RemoveDestroyedKeys(surgeonOps);
                RemoveDestroyedKeys(experiencedFamilyMasks);
            }
            Scribe_Collections.Look(ref gauges, "traumaGauges",
                LookMode.Reference, LookMode.Deep, ref gaugeKeysWork, ref gaugeValuesWork);
            Scribe_Collections.Look(ref cooldowns, "traumaCooldowns", LookMode.Deep);
            Scribe_Collections.Look(ref surgeonOps, "traumaSurgeonOps",
                LookMode.Reference, LookMode.Value, ref surgeonKeysWork, ref surgeonValuesWork);
            Scribe_Collections.Look(ref experiencedFamilyMasks, "traumaExperiencedFamilies",
                LookMode.Reference, LookMode.Value, ref familyMaskKeysWork, ref familyMaskValuesWork);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (gauges == null) gauges = new Dictionary<Pawn, GaugeSet>();
                if (cooldowns == null) cooldowns = new List<TraumaCooldown>();
                if (surgeonOps == null) surgeonOps = new Dictionary<Pawn, int>();
                if (experiencedFamilyMasks == null) experiencedFamilyMasks = new Dictionary<Pawn, int>();
            }
        }
    }
}
