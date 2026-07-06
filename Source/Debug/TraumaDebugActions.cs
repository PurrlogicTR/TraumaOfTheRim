using System;
using System.Linq;
using LudeonTK;
using Psyche;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Outils de test in-game (menu dev > Debug actions menu > "Trauma of the Rim").
    // Toutes les actions agissent sur le pawn ACTUELLEMENT SELECTIONNE.
    // Concu pour tester toute la boucle sans avoir a jouer/attendre.
    public static class TraumaDebugActions
    {
        private const string Category = "Trauma of the Rim";

        private static Pawn Selected() => Find.Selector.SingleSelectedThing as Pawn;

        // Premiere condition mentale (n'importe quel hediff a ConditionExtension), pas que Trauma_Acute.
        private static Hediff GetTrauma(Pawn p) =>
            p?.health?.hediffSet?.hediffs?.FirstOrDefault(h => h.def.HasModExtension<ConditionExtension>());

        private static void Msg(string text, Pawn p = null) =>
            Messages.Message(text, p, MessageTypeDefOf.NeutralEvent, false);

        [DebugAction(Category, "Apply acute trauma (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ApplyTrauma()
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }

            try
            {
                p.health.AddHediff(TraumaDefOf.Trauma_Acute);
                Msg($"Trauma applique a {p.LabelShort}", p);
            }
            catch (Exception e)
            {
                Log.Error($"[Trauma] echec apply sur {p?.LabelShort}: {e}");
            }
        }

        [DebugAction(Category, "Apply random condition (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ApplyRandomCondition()
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }

            var defs = DefDatabase<HediffDef>.AllDefsListForReading
                .Where(d => d.HasModExtension<ConditionExtension>()).ToList();
            if (defs.Count == 0) { Msg("[Trauma] aucune condition definie"); return; }

            HediffDef def = defs.RandomElement();
            p.health.AddHediff(def);
            Msg($"{def.LabelCap} applique a {p.LabelShort}", p);
        }

        [DebugAction(Category, "Severity +0.25 (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SeverityUp() => AdjustSeverity(0.25f);

        [DebugAction(Category, "Severity -0.25 (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SeverityDown() => AdjustSeverity(-0.25f);

        [DebugAction(Category, "Severity -> severe 0.9 (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SeveritySevere()
        {
            Pawn p = Selected();
            Hediff h = GetTrauma(p);
            if (h == null) { Msg("[Trauma] pas de trauma sur ce pawn"); return; }

            h.Severity = 0.9f;
            Msg($"Severity -> severe sur {p.LabelShort} (moral -25 attendu)", p);
        }

        private static void AdjustSeverity(float delta)
        {
            Pawn p = Selected();
            Hediff h = GetTrauma(p);
            if (h == null) { Msg("[Trauma] pas de trauma sur ce pawn"); return; }

            h.Severity = Math.Max(0f, h.Severity + delta);
            if (h.Severity <= 0.001f)
            {
                p.health.RemoveHediff(h);
                Msg($"Trauma gueri sur {p.LabelShort}", p);
                return;
            }

            Msg($"{p.LabelShort}: severity {h.Severity:F2} (stage {h.CurStageIndex})", p);
        }

        [DebugAction(Category, "Toggle Tranquil sedation (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ToggleSedation()
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }

            Hediff sedation = p.health.hediffSet.GetFirstHediffOfDef(TraumaDefOf.Trauma_Hediff_Tranquil);
            if (sedation != null)
            {
                p.health.RemoveHediff(sedation);
                Msg($"Sedation retiree de {p.LabelShort}", p);
            }
            else
            {
                p.health.AddHediff(TraumaDefOf.Trauma_Hediff_Tranquil);
                Msg($"Sedation appliquee a {p.LabelShort} (= sous traitement)", p);
            }
        }

        [DebugAction(Category, "Force crystallize (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ForceCrystallize()
        {
            Pawn p = Selected();
            Hediff h = GetTrauma(p);
            HediffComp_Trauma comp = h?.TryGetComp<HediffComp_Trauma>();
            if (comp == null) { Msg("[Trauma] pas de trauma aigu sur ce pawn"); return; }

            comp.DebugForceCrystallize();
            Msg($"Trauma cristallise sur {p.LabelShort} (voir l'onglet traits)", p);
        }

        [DebugAction(Category, "Dump trauma state (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DumpTrauma()
        {
            Pawn p = Selected();
            Hediff h = GetTrauma(p);
            if (h == null) { Msg($"[Trauma] {p?.LabelShort}: pas de trauma aigu"); return; }

            HediffComp_Trauma comp = h.TryGetComp<HediffComp_Trauma>();
            Log.Message($"[Trauma] {p.LabelShort}: {comp?.DebugSummary() ?? "comp absent"}");
            Msg($"[Trauma] {p.LabelShort}: severity {h.Severity:F2}, stage {h.CurStageIndex}", p);
        }

        // ===================================================================
        // Modele causal (Module A) : un canal de test par famille.
        // ===================================================================

        // Famille 1 : choc subi. Tire pondere dans AcuteShock (chance forcee a 1).
        [DebugAction(Category, "Family 1: trigger acute shock (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void TriggerAcuteShock()
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }

            TraumaTriggers.TryTriggerFamily(p, TraumaCauseFamily.AcuteShock, 1f, "Trauma_Cause_NearDeath");
            Msg($"{p.LabelShort}: choc subi tire (voir onglet Psyche). Refais pour varier.", p);
        }

        // Famille 2 (perte) : pose directe de la culpabilite du survivant.
        [DebugAction(Category, "Family 2: apply survivor guilt (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ApplySurvivorGuilt()
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }
            if (TraumaDefOf.Trauma_SurvivorGuilt == null) { Msg("[Trauma] def absente"); return; }

            p.health.AddHediff(TraumaDefOf.Trauma_SurvivorGuilt);
            Msg($"Culpabilite du survivant appliquee a {p.LabelShort}", p);
        }

        // Famille 3 : remplit une jauge d'accumulation et force l'emergence immediate.
        [DebugAction(Category, "Family 3: emerge depression (misery) (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EmergeMisery() => ForceEmerge(AccumulationGauge.Misery, "depression");

        [DebugAction(Category, "Family 3: emerge anxiety (stress) (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EmergeStress() => ForceEmerge(AccumulationGauge.Stress, "anxiete");

        [DebugAction(Category, "Family 3: emerge paranoia (social) (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void EmergeSocial() => ForceEmerge(AccumulationGauge.Social, "paranoia");

        private static void ForceEmerge(AccumulationGauge gauge, string label)
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }

            GameComponent_TraumaWatcher comp = GameComponent_TraumaWatcher.Get();
            if (comp == null) { Msg("[Trauma] moteur d'accumulation absent"); return; }

            comp.DebugForceEmerge(p, gauge);
            Msg($"{p.LabelShort}: jauge {gauge} remplie -> {label} attendue", p);
        }

        // Famille 4 : pose directe de la predisposition bipolaire (innee).
        [DebugAction(Category, "Family 4: apply innate bipolar (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ApplyBipolar()
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }
            if (TraumaDefOf.Trauma_Bipolar == null) { Msg("[Trauma] def bipolar absente"); return; }

            p.health.AddHediff(TraumaDefOf.Trauma_Bipolar);
            Msg($"Bipolaire (inne) applique a {p.LabelShort}", p);
        }

        // Chaine : force la degenerescence du trauma courant en dissociation.
        [DebugAction(Category, "Chain: degenerate to dissociation (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ForceDissociation()
        {
            Pawn p = Selected();
            Hediff h = GetTrauma(p);
            HediffComp_Trauma comp = h?.TryGetComp<HediffComp_Trauma>();
            if (comp == null) { Msg("[Trauma] pose d'abord un trauma de choc (PTSD...)"); return; }

            comp.DebugForceDegenerate();
            Msg($"{p.LabelShort}: degenerescence -> dissociation", p);
        }

        // Lecture des jauges d'accumulation du pawn (misere / stress / social).
        [DebugAction(Category, "Dump accumulation gauges (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DumpGauges()
        {
            Pawn p = Selected();
            if (p == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }

            GameComponent_TraumaWatcher comp = GameComponent_TraumaWatcher.Get();
            GaugeSet g = comp?.DebugGetGauges(p);
            if (g == null) { Msg($"[Trauma] {p.LabelShort}: aucune jauge (tick pas encore passe)"); return; }

            Log.Message($"[Trauma] {p.LabelShort} jauges (jours): misere={g.misery:F2} stress={g.stress:F2} social={g.social:F2}");
            Msg($"{p.LabelShort}: misere {g.misery:F1}j / stress {g.stress:F1}j / social {g.social:F1}j", p);
        }

        // ===================================================================
        // Personnalite (Core Psyche) : mute des facettes pour tester la derive.
        // ===================================================================

        [DebugAction(Category, "Personality: dump psyche (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void DumpPersonality()
        {
            Pawn p = Selected();
            if (!PsycheReady(p)) return;

            Log.Message($"[Trauma] {p.LabelShort} psyche: " +
                $"resist={p.Node(TraumaPsycheDefOf.Psyche_Node_ShockResistance):F2} " +
                $"stab={p.Node(TraumaPsycheDefOf.Psyche_Node_Stability):F2} " +
                $"optim={p.Node(TraumaPsycheDefOf.Psyche_Node_Optimism):F2} " +
                $"irrit={p.Node(TraumaPsycheDefOf.Psyche_Node_Irritability):F2} | " +
                $"selfEsteem={p.Facet(TraumaPsycheDefOf.Psyche_Facet_SelfEsteem):F2} " +
                $"trust={p.Facet(TraumaPsycheDefOf.Psyche_Facet_Trust):F2} " +
                $"grounding={p.Facet(TraumaPsycheDefOf.Psyche_Facet_Grounding):F2}");
            Msg($"{p.LabelShort}: psyche dans le log (voir aussi onglet Psyche)", p);
        }

        [DebugAction(Category, "Personality: harden (shock resistance +) (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void HardenResilience() =>
            Slam("endurci (+resistance)",
                ("Psyche_Facet_SelfEsteem", 0.3f), ("Psyche_Facet_Grounding", 0.2f), ("Psyche_Facet_Anxiety", -0.2f));

        // "extreme/make" : delta +-2 -> clampe au pole en UN clic, quel que soit le point
        // de depart (outil de test ; en jeu la derive reste progressive).
        [DebugAction(Category, "Personality: push shock resistance to extreme (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ExtremeResilience() =>
            Slam("resistance extreme",
                ("Psyche_Facet_SelfEsteem", 2f), ("Psyche_Facet_Grounding", 2f), ("Psyche_Facet_Anxiety", -2f));

        [DebugAction(Category, "Personality: spike volatility to extreme (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ExtremeTemperament() =>
            Slam("volatilite extreme", ("Psyche_Facet_Volatility", 2f));

        // Pour tester l'aura : rendre le colon franchement Optimiste (+) ou Pessimiste (-).
        [DebugAction(Category, "Personality: make optimist (aura +) (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MakeOptimist() =>
            Slam("optimiste (aura +)", ("Psyche_Facet_Pessimism", -2f), ("Psyche_Facet_Anxiety", -2f));

        [DebugAction(Category, "Personality: make pessimist (aura -) (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MakePessimist() =>
            Slam("pessimiste (aura -)", ("Psyche_Facet_Pessimism", 2f), ("Psyche_Facet_Anxiety", 2f));

        // --- Caractere : nodes pour tester compat / culpabilite / brutalite ---
        [DebugAction(Category, "Psych: make brutal (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MakeBrutal() => Slam("brutal", ("Psyche_Facet_Compassion", -2f));

        [DebugAction(Category, "Psych: make compassionate (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MakeCompassionate() => Slam("compatissant", ("Psyche_Facet_Compassion", 2f));

        [DebugAction(Category, "Psych: make manipulative (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MakeManipulative() =>
            Slam("manipulateur", ("Psyche_Facet_Integrity", -2f), ("Psyche_Facet_Cooperation", 2f));

        [DebugAction(Category, "Psych: make ambitious (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MakeAmbitious() =>
            Slam("ambitieux",
                ("Psyche_Facet_Assertiveness", 2f), ("Psyche_Facet_Diligence", 2f), ("Psyche_Facet_Humility", -2f));

        // Mute une serie de facettes (par defName) sur le pion selectionne, avec derive
        // correlee, puis confirme. Resout par DefDatabase (debug : pas besoin de DefOf).
        private static void Slam(string label, params (string facet, float delta)[] sets)
        {
            Pawn p = Selected();
            if (!PsycheReady(p)) return;
            foreach ((string facet, float delta) s in sets)
            {
                PsycheFacetDef f = DefDatabase<PsycheFacetDef>.GetNamedSilentFail(s.facet);
                if (f != null) p.Mutate(f, s.delta, correlated: true);
            }
            Msg($"{p.LabelShort}: {label}", p);
        }

        private static bool PsycheReady(Pawn p)
        {
            if (p == null) { Msg("[Trauma] selectionne un pawn d'abord"); return false; }
            if (!p.HasPsyche()) { Msg("[Trauma] pas de psyche sur ce pion"); return false; }
            return true;
        }

        // ===================================================================
        // Module D : arc Mad Scientist (chirurgien).
        // ===================================================================

        // +5 operations sombres d'un coup (passe par le vrai chemin : maitrise + folie
        // + derive de compassion). 5 ops = palier 1, 15 = palier 2, 25 = palier 3.
        [DebugAction(Category, "Mad Science: +5 surgeon ops (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MadScienceOps()
        {
            Pawn p = Selected();
            if (p == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }

            GameComponent_TraumaWatcher comp = GameComponent_TraumaWatcher.Get();
            if (comp == null) { Msg("[Trauma] moteur absent"); return; }

            for (int i = 0; i < 5; i++) comp.OnSurgeonOperated(p, SurgeryOpKind.Vivisection);
            int ops = comp.GetSurgeonOps(p);
            Msg($"{p.LabelShort}: {ops} ops (palier {MadScience.DegreeForOps(ops)})", p);
        }

        // Slice 2 : pose directe de la sequelle de lobotomie (test des effets).
        [DebugAction(Category, "Slice2: apply lobotomized (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ApplyLobotomized()
        {
            Pawn p = Selected();
            if (p?.health == null) { Msg("[Trauma] selectionne un pawn d'abord"); return; }
            if (TraumaDefOf.Trauma_Lobotomized == null) { Msg("[Trauma] def absente"); return; }
            if (!p.health.hediffSet.HasHediff(TraumaDefOf.Trauma_Lobotomized))
            {
                p.health.AddHediff(TraumaDefOf.Trauma_Lobotomized);
            }
            Msg($"{p.LabelShort}: lobotomise (conscience effondree)", p);
        }

        // Slice 2 : octroi direct du trait Terrorise (test du trade + plancher d'humeur).
        [DebugAction(Category, "Slice2: apply terrorized trait (selected)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ApplyTerrorized()
        {
            Pawn p = Selected();
            if (p?.story?.traits == null) { Msg("[Trauma] selectionne un pawn avec story"); return; }
            if (TraumaDefOf.Trauma_Terrorized == null) { Msg("[Trauma] def absente"); return; }
            if (!p.story.traits.HasTrait(TraumaDefOf.Trauma_Terrorized))
            {
                p.story.traits.GainTrait(new Trait(TraumaDefOf.Trauma_Terrorized, 1, true));
            }
            Msg($"{p.LabelShort}: terrorise (stable, lent, humeur -5)", p);
        }

        // ===================================================================
        // Assets : spawn d'items pour voir les visuels (sans craft/attente).
        // ===================================================================

        // Pose 3 piles d'anxiolytique (1 / 25 / 75) pour voir les 3 textures de
        // stack (_a / _b / _c) cote a cote sur la map.
        [DebugAction(Category, "Spawn anxiolytic stacks (x1/x25/x75)", actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnAnxiolytic() => SpawnDrugTiers("Trauma_Drug_Anxiolytic");

        private static void SpawnDrugTiers(string defName)
        {
            Map map = Find.CurrentMap;
            if (map == null) { Msg("[Trauma] pas de map"); return; }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null) { Msg($"[Trauma] def {defName} absente"); return; }

            IntVec3 root = Selected()?.Position ?? map.Center;
            foreach (int count in new[] { 1, 25, 75 })
            {
                Thing t = ThingMaker.MakeThing(def);
                t.stackCount = Math.Min(count, def.stackLimit);
                GenPlace.TryPlaceThing(t, root, map, ThingPlaceMode.Near);
            }
            Msg($"{def.label} : 3 piles posees (1/25/75) -> 3 visuels de stack", Selected());
        }
    }
}
