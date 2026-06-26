using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Jauges d'accumulation d'un colon, exprimees en JOURS de pression cumulee.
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

    // Periode blanche : un (pawn, condition) ne peut pas reapparaitre avant expireTick.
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

    // Moteur d'accumulation (Famille 3 chronique + composante sociale de la Famille 2)
    // et registre des periodes blanches. Surveille lentement chaque colon :
    //   - misere  : humeur effondree sur la duree            -> depression
    //   - stress  : besoins vitaux bas + craquages repetes   -> anxiete
    //   - social  : plusieurs relations toxiques             -> paranoia
    // Quand une jauge franchit le seuil (accumulationThreshold, en jours) de la condition
    // mappee, la condition emerge (avec notification). Anti-cascade : l'accumulation est
    // fortement ralentie quand le colon porte deja 2 conditions.
    public class GameComponent_TraumaWatcher : GameComponent
    {
        private const int TickInterval = 2500;            // ~1 heure de jeu
        private const float MiseryMoodCeiling = 0.30f;     // sous ce moral : misere
        private const float RestLowCeiling = 0.28f;        // repos sous ce seuil : pression stress
        private const float FoodLowCeiling = 0.28f;        // nourriture sous ce seuil : pression stress
        private const int StrongNegativeOpinion = -50;     // opinion <= : relation VRAIMENT toxique (haine)
        private const int StrongNegativeCount = 2;         // nb minimum de relations toxiques
        private const int AllyOpinion = 20;                // opinion >= : relation amicale (contrepoids)
        private const float RecoverFactor = 0.5f;          // les jauges retombent a demi-vitesse
        private const float CappedAccumulationFactor = 0.25f; // accumulation ralentie a 2 conditions
        private const float MentalBreakStressDays = 1.5f;  // bump stress par crise mentale vanilla
        private const int RefractoryTicks = 8 * 60000;     // periode blanche : 8 jours

        // --- Derive de personnalite (Module B) : la psyche se forge par le vecu. ---
        private const float DriftEmergeResilience = -0.05f;   // une condition surgit : on s'effrite
        private const float DriftEmergeGauge = -0.04f;        // pousse l'axe lie a la jauge cause
        private const float DriftCrystAfflResil = -0.10f;     // cicatrice figee : durcit en mauvais
        private const float DriftCrystAfflOptim = -0.05f;
        private const float DriftCrystVirtueResil = 0.12f;    // surmonte : on en sort plus fort
        private const float DriftCrystVirtueOptim = 0.06f;
        private const float DriftMentalBreak = 0.04f;         // chaque craquage rend plus volatile
        private const float DriftTherapy = 0.03f;             // une seance reussie reconsolide

        private static readonly float DayStep = TickInterval / 60000f;

        private Dictionary<Pawn, GaugeSet> gauges = new Dictionary<Pawn, GaugeSet>();
        private List<Pawn> gaugeKeysWork;
        private List<GaugeSet> gaugeValuesWork;
        private List<TraumaCooldown> cooldowns = new List<TraumaCooldown>();

        private Dictionary<Pawn, PersonalityProfile> personalities = new Dictionary<Pawn, PersonalityProfile>();
        private List<Pawn> persKeysWork;
        private List<PersonalityProfile> persValuesWork;

        // Cache jauge -> conditions mappees (construit une fois, partage).
        private static Dictionary<AccumulationGauge, List<HediffDef>> conditionsByGauge;

        public GameComponent_TraumaWatcher(Game game) { }

        public static GameComponent_TraumaWatcher Get() =>
            Current.Game?.GetComponent<GameComponent_TraumaWatcher>();

        public override void GameComponentTick()
        {
            if (Find.TickManager.TicksGame % TickInterval != 0) return;

            CleanupStale();
            // Snapshot : UpdatePawn lit/regenere des listes de colons partagees.
            foreach (Pawn p in PawnsFinder.AllMaps_FreeColonistsSpawned.ToList())
            {
                UpdatePawn(p);
            }
        }

        private void UpdatePawn(Pawn p)
        {
            if (p?.needs?.mood == null || p.health == null) return;

            if (!gauges.TryGetValue(p, out GaugeSet g))
            {
                g = new GaugeSet();
                gauges[p] = g;
            }

            // Seed paresseux du profil AVANT toute modulation (couvre les anciennes
            // sauvegardes ; contexte tick = synchronise, sur en multijoueur).
            if (TraumaMod.Settings.enablePersonality) GetOrCreateProfile(p);

            // Anti-cascade : si le colon porte deja 2 conditions, on ralentit fortement
            // la montee des autres jauges (pas de cascade infinie, pas de burst au deblocage).
            float factor = TraumaTriggers.CountConditions(p) >= 2 ? CappedAccumulationFactor : 1f;

            float mood = p.needs.mood.CurLevelPercentage;
            Integrate(ref g.misery, mood < MiseryMoodCeiling, factor);
            Integrate(ref g.stress, HasLowVitalNeeds(p), factor);
            Integrate(ref g.social, IsSociallyStrained(p), factor);

            TryEmerge(p, AccumulationGauge.Misery, ref g.misery, "Trauma_Cause_Misery");
            TryEmerge(p, AccumulationGauge.Stress, ref g.stress, "Trauma_Cause_Stress");
            TryEmerge(p, AccumulationGauge.Social, ref g.social, "Trauma_Cause_Social");

            // Module D : un chirurgien "Detraque" (degre 3) a de rares micro-crises legeres.
            MaybeMadScienceBreak(p);
        }

        private static void Integrate(ref float gauge, bool pressure, float factor)
        {
            if (pressure) gauge += DayStep * factor;
            else gauge = Mathf.Max(0f, gauge - DayStep * RecoverFactor);
        }

        // Stress : besoins vitaux durablement bas (privation chronique).
        private static bool HasLowVitalNeeds(Pawn p)
        {
            bool restLow = p.needs.rest != null && p.needs.rest.CurLevel < RestLowCeiling;
            bool foodLow = p.needs.food != null && p.needs.food.CurLevel < FoodLowCeiling;
            return restLow || foodLow;
        }

        // Social : l'hostilite doit etre REELLE (haine, pas antipathie) et DOMINANTE
        // (plus d'ennemis que d'amis). Le ratio ne scale pas avec la taille de la colonie :
        // un colon bien entoure ne devient pas parano meme avec 2-3 ennemis.
        private static bool IsSociallyStrained(Pawn p)
        {
            if (p.relations == null || p.Map?.mapPawns == null) return false;
            List<Pawn> others = p.Map.mapPawns.FreeColonistsSpawned.Where(o => o != p).ToList();
            if (others.Count == 0) return false;

            int toxic = others.Count(o => p.relations.OpinionOf(o) <= StrongNegativeOpinion);
            int allies = others.Count(o => p.relations.OpinionOf(o) >= AllyOpinion);
            return toxic >= StrongNegativeCount && toxic > allies;
        }

        private void TryEmerge(Pawn p, AccumulationGauge gauge, ref float value, string causeKey)
        {
            HediffDef cond = PickCondition(gauge, p);
            if (cond == null) return;

            ConditionExtension ext = cond.GetModExtension<ConditionExtension>();
            float threshold = ext != null ? ext.accumulationThreshold : 7f;
            // Personnalite (Module B) : Fragile emerge plus vite, Endurci plus lentement.
            threshold *= PersonalityModulation.AccumulationThresholdFactor(GetProfile(p), gauge);
            if (value < threshold) return;

            if (TraumaTriggers.ApplyCondition(p, cond, causeKey))
            {
                value = 0f;
            }
            else
            {
                value = threshold; // plafond tant qu'on ne peut pas declencher
            }
        }

        // Crise mentale vanilla : nourrit la jauge de stress (anxiete construite par les craquages).
        public void BumpStress(Pawn p)
        {
            if (p == null) return;
            if (!gauges.TryGetValue(p, out GaugeSet g))
            {
                g = new GaugeSet();
                gauges[p] = g;
            }
            g.stress += MentalBreakStressDays;
        }

        // --- Personnalite (Module B) ---------------------------------------
        public PersonalityProfile GetProfile(Pawn p) =>
            p != null && personalities.TryGetValue(p, out PersonalityProfile prof) ? prof : null;

        public PersonalityProfile GetOrCreateProfile(Pawn p)
        {
            if (!PersonalityModulation.IsSubject(p)) return null;
            if (!personalities.TryGetValue(p, out PersonalityProfile prof))
            {
                prof = PersonalitySeeder.Generate(p);
                personalities[p] = prof;
            }
            return prof;
        }

        // Decale un axe, applique le clamp, et signale au joueur tout franchissement
        // d'un pole extreme (une fois, avec hysteresis cote profil).
        public void Nudge(Pawn p, PersonalityAxis axis, float delta)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return;
            PersonalityProfile prof = GetOrCreateProfile(p);
            if (prof == null) return;

            string crossed = prof.Nudge(axis, delta);
            if (crossed != null)
            {
                Messages.Message(
                    "Trauma_Personality_Shift".Translate(p.LabelShortCap, PersonalityText.PoleLabelFromKey(crossed)),
                    p, MessageTypeDefOf.NeutralEvent);
            }
        }

        // Dimensions psychologiques (Module C) : decale une dimension, signale le tag franchi.
        public void NudgeDim(Pawn p, PsychDimension dim, float delta)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return;
            PersonalityProfile prof = GetOrCreateProfile(p);
            if (prof == null) return;

            string crossed = prof.NudgeDim(dim, delta);
            if (crossed != null)
            {
                Messages.Message(
                    "Trauma_Personality_Shift".Translate(p.LabelShortCap, PsychText.TagLabelFromKey(crossed)),
                    p, MessageTypeDefOf.NeutralEvent);
            }
        }

        public float DimLevel(Pawn p, PsychDimension dim) => GetProfile(p)?.GetDim(dim) ?? 0f;

        // Une condition vient d'emerger : la psyche encaisse (Resilience -) et l'axe
        // lie au canal causal recule.
        public void OnConditionEmerged(Pawn p, HediffDef def)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return;
            Nudge(p, PersonalityAxis.Resilience, DriftEmergeResilience);

            AccumulationGauge gauge = def?.GetModExtension<ConditionExtension>()?.gauge ?? AccumulationGauge.None;
            switch (gauge)
            {
                case AccumulationGauge.Misery: Nudge(p, PersonalityAxis.Optimism, DriftEmergeGauge); break;
                case AccumulationGauge.Social: Nudge(p, PersonalityAxis.Sociability, DriftEmergeGauge); break;
                case AccumulationGauge.Stress: Nudge(p, PersonalityAxis.Temperament, -DriftEmergeGauge); break;
            }
        }

        // Un trauma a cristallise : affliction -> on durcit en mauvais ; vertu -> on
        // en ressort plus solide et plus lumineux. C'est l'arc de personnage visible.
        public void OnCrystallized(Pawn p, bool virtue)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return;
            if (virtue)
            {
                Nudge(p, PersonalityAxis.Resilience, DriftCrystVirtueResil);
                Nudge(p, PersonalityAxis.Optimism, DriftCrystVirtueOptim);
            }
            else
            {
                Nudge(p, PersonalityAxis.Resilience, DriftCrystAfflResil);
                Nudge(p, PersonalityAxis.Optimism, DriftCrystAfflOptim);
            }
        }

        public void OnMentalBreak(Pawn p) => Nudge(p, PersonalityAxis.Temperament, DriftMentalBreak);

        public void OnTherapy(Pawn p) => Nudge(p, PersonalityAxis.Resilience, DriftTherapy);

        // --- Module D : arc Mad Scientist ----------------------------------
        // Un colon vient de realiser une de NOS operations en tant que chirurgien.
        // Monte son compteur (maitrise + folie), pousse l'Empathie, et fait monter le
        // trait Trauma_MadScience aux paliers franchis.
        public void OnSurgeonOperated(Pawn surgeon, SurgeryOpKind kind, Pawn patient = null)
        {
            if (surgeon == null || !TraumaMod.Settings.enablePersonality) return;
            PersonalityProfile prof = GetOrCreateProfile(surgeon);
            if (prof == null) return;

            int before = MadScience.DegreeForOps(prof.opsDone);
            prof.opsDone += MadScience.Corruption(kind);
            int after = MadScience.DegreeForOps(prof.opsDone);

            float emp = MadScience.EmpathyDelta(kind);
            if (emp != 0f) NudgeDim(surgeon, PsychDimension.Empathy, emp);

            if (after > before) ApplyMadScienceDegree(surgeon, after);

            // Chaque op marque les deux : souvenir cote patient, et cote chirurgien tant
            // qu'il n'est pas trop endurci (le remords s'eteint avec l'empathie).
            ApplyOperationMoods(surgeon, patient, kind);
        }

        private void ApplyOperationMoods(Pawn surgeon, Pawn patient, SurgeryOpKind kind)
        {
            bool stillFeelsIt = DimLevel(surgeon, PsychDimension.Empathy) > MadScience.BrutalGuiltFloor;
            switch (kind)
            {
                case SurgeryOpKind.Conditioning:
                    // Terreur : la victime encaisse fort, le chirurgien culpabilise s'il le sent encore.
                    TryMemory(patient, TraumaDefOf.Trauma_Thought_WasInterrogated);
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidInterrogation);
                    break;
                case SurgeryOpKind.NeuralImplant:
                    TryMemory(patient, TraumaDefOf.Trauma_Thought_GotImplant);
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidImplant);
                    break;
                case SurgeryOpKind.Lobotomy:
                case SurgeryOpKind.Vivisection:
                    // Affect plat / victime mourante : pas de souvenir exploitable. Seul le chirurgien marque.
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidInterrogation);
                    break;
                case SurgeryOpKind.Mutilation:
                    TryMemory(patient, TraumaDefOf.Trauma_Thought_WasInterrogated);
                    if (stillFeelsIt) TryMemory(surgeon, TraumaDefOf.Trauma_Thought_DidInterrogation);
                    break;
                case SurgeryOpKind.Experiment:
                    // Sac a XP : le sujet est blesse (pas de souvenir dedie), le chirurgien
                    // culpabilise tant qu'il n'est pas endurci.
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

        // Degre 3 uniquement : rare micro-crise courte et non agressive (un coup de blues).
        // On reste LEGER : on ne punit pas le joueur qui prend le temps de jouer l'arc.
        private static void MaybeMadScienceBreak(Pawn p)
        {
            if (!TraumaMod.Settings.enablePersonality) return;
            TraitDef def = TraumaDefOf.Trauma_MadScience;
            if (def == null || p.story?.traits == null) return;

            Trait t = p.story.traits.GetTrait(def);
            if (t == null || t.Degree < 3) return;
            if (p.MentalStateDef != null) return; // deja en crise
            if (!Rand.Chance(MadScience.Tier3BreakChancePerCheck)) return;

            MentalStateDef state = DefDatabase<MentalStateDef>.GetNamedSilentFail("Wander_Sad")
                ?? DefDatabase<MentalStateDef>.GetNamedSilentFail("Wander_OwnRoom");
            if (state == null) return;

            p.mindState?.mentalStateHandler?.TryStartMentalState(
                state, "Trauma_MadScience_BreakReason".Translate(p.LabelShortCap));
        }

        // --- Periode blanche -----------------------------------------------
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

        // --- Lecture pour l'affichage (Need de stabilite) ------------------
        // Pression la plus haute des 3 jauges, normalisee 0..1 (jauge / seuil).
        public float HighestPressure01(Pawn p)
        {
            if (p == null || !gauges.TryGetValue(p, out GaugeSet g)) return 0f;
            float m = Normalized(AccumulationGauge.Misery, g.misery);
            float s = Normalized(AccumulationGauge.Stress, g.stress);
            float so = Normalized(AccumulationGauge.Social, g.social);
            return Mathf.Clamp01(Mathf.Max(m, Mathf.Max(s, so)));
        }

        // Detail des 3 pressions pour l'infobulle du Need (null si rien suivi).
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
            // On ne tire que parmi les conditions de cette jauge que le pawn ne porte PAS deja
            // (evite de "gacher" une emergence sur un doublon, et la jauge coincee au seuil).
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

            // La personnalite SURVIT aux transitions de map (caravane, etc.) : on ne
            // purge qu'a la mort/destruction reelle du pawn.
            List<Pawn> staleProfiles = personalities.Keys
                .Where(p => p == null || p.Dead || p.Discarded)
                .ToList();
            foreach (Pawn p in staleProfiles) personalities.Remove(p);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref gauges, "traumaGauges",
                LookMode.Reference, LookMode.Deep, ref gaugeKeysWork, ref gaugeValuesWork);
            Scribe_Collections.Look(ref cooldowns, "traumaCooldowns", LookMode.Deep);
            Scribe_Collections.Look(ref personalities, "traumaPersonalities",
                LookMode.Reference, LookMode.Deep, ref persKeysWork, ref persValuesWork);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (gauges == null) gauges = new Dictionary<Pawn, GaugeSet>();
                if (cooldowns == null) cooldowns = new List<TraumaCooldown>();
                if (personalities == null) personalities = new Dictionary<Pawn, PersonalityProfile>();
            }
        }

        // --- Hooks de debug (dev mode) -------------------------------------
        public GaugeSet DebugGetGauges(Pawn p)
        {
            gauges.TryGetValue(p, out GaugeSet g);
            return g;
        }

        public void DebugForceEmerge(Pawn p, AccumulationGauge gauge)
        {
            if (!gauges.TryGetValue(p, out GaugeSet g))
            {
                g = new GaugeSet();
                gauges[p] = g;
            }
            switch (gauge)
            {
                case AccumulationGauge.Misery: g.misery = 9999f; TryEmerge(p, gauge, ref g.misery, "Trauma_Cause_Misery"); break;
                case AccumulationGauge.Stress: g.stress = 9999f; TryEmerge(p, gauge, ref g.stress, "Trauma_Cause_Stress"); break;
                case AccumulationGauge.Social: g.social = 9999f; TryEmerge(p, gauge, ref g.social, "Trauma_Cause_Social"); break;
            }
        }
    }
}
