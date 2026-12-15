using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Declencheurs de conditions mentales, modele CAUSAL (Module A).
    // Une cause ne tire QUE dans sa famille. Les conditions chroniques (jauge != None)
    // et innees ne se tirent jamais par evenement. Toute pose de condition passe par
    // ApplyCondition : eligibilite, recidive et periode blanche.
    // Harmony POSTFIX uniquement -> additif, compatible.
    public static class TraumaTriggers
    {
        // Point de passage UNIQUE : pose un premier episode ou aggrave la condition
        // acquise deja active. Les episodes legers restent silencieux.
        // causeKey = cle Keyed decrivant la cause (ex. "Trauma_Cause_NearDeath").
        public static bool ApplyCondition(Pawn p, HediffDef def, string causeKey)
        {
            if (def == null || !IsEligible(p)) return false;

            ConditionExtension ext = def.GetModExtension<ConditionExtension>();
            if (ext == null) return false;

            Hediff active = ActiveAcquiredCondition(p);
            if (ext.causeFamily != TraumaCauseFamily.Innate && active != null)
            {
                active.TryGetComp<HediffComp_Trauma>()?.ApplyRepeatedShock(ext.causeFamily, causeKey);
                return true;
            }

            if (p.health.hediffSet.HasHediff(def)) return false;

            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();
            if (watcher != null && watcher.IsOnCooldown(p, def)) return false;

            bool recurrence = watcher?.RegisterEpisode(p, ext.causeFamily) ?? false;
            p.health.AddHediff(def);
            p.health.hediffSet.GetFirstHediffOfDef(def)
                ?.TryGetComp<HediffComp_Trauma>()
                ?.ConfigureEpisode(recurrence, causeKey);
            watcher?.OnConditionEmerged(p, def);
            return true;
        }

        // Tire une condition de la famille donnee (pondere par familyWeight).
        public static void TryTriggerFamily(Pawn p, TraumaCauseFamily family, float chance, string causeKey)
        {
            if (!IsEligible(p)) return;
            if (chance <= 0f || !Rand.Chance(chance)) return;

            HediffDef pick = PickFromFamily(family, p);
            ApplyCondition(p, pick, causeKey);
        }

        // Pose une condition precise (hooks evenementiels cibles, moteur d'accumulation).
        public static void TryAddSpecific(Pawn p, HediffDef def, string causeKey)
        {
            ApplyCondition(p, def, causeKey);
        }

        // Garde-fou commun : colon humanlike adulte vivant. La limite d'une condition
        // acquise est appliquee dans ApplyCondition, qui transforme les nouveaux chocs
        // en aggravation plutot qu'en carte supplementaire.
        public static bool IsEligible(Pawn p)
        {
            if (p == null || p.Dead || p.health == null || p.story == null) return false;
            if (p.RaceProps == null || !p.RaceProps.Humanlike) return false;
            // Charnel only : exclut androides/mecanoides humanlike (Android Tiers, VRE Android...).
            if (!p.RaceProps.IsFlesh) return false;
            if (!p.IsColonist) return false;
            // Adulte only : exclut enfants/bebes (Biotech). Sans Biotech, tous adultes.
            if (!p.DevelopmentalStage.Adult()) return false;

            return true;
        }

        private static Hediff ActiveAcquiredCondition(Pawn p)
        {
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                ConditionExtension ext = hediffs[i].def.GetModExtension<ConditionExtension>();
                if (ext != null && ext.causeFamily != TraumaCauseFamily.Innate)
                    return hediffs[i];
            }
            return null;
        }

        public static int CountConditions(Pawn p)
        {
            // Les appelants ne testent que la borne < 2 / >= 2 : on s'arrete des qu'on atteint 2.
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            int count = 0;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i].def.HasModExtension<ConditionExtension>())
                {
                    count++;
                    if (count >= 2) return count;
                }
            }
            return count;
        }

        public static int CountAcquiredConditions(Pawn p)
        {
            List<Hediff> hediffs = p.health.hediffSet.hediffs;
            int count = 0;
            for (int i = 0; i < hediffs.Count; i++)
            {
                ConditionExtension ext = hediffs[i].def.GetModExtension<ConditionExtension>();
                if (ext != null && ext.causeFamily != TraumaCauseFamily.Innate)
                    count++;
            }
            return count;
        }

        // Traits laisses par le trauma (sorties de cristallisation, terreur conditionnee).
        // Le prefixe Trauma_ seul ne suffit pas : Trauma_Empath est un trait de naissance et
        // Trauma_MadScience l'arc du chirurgien. Avec eux, un empathe sans aucun trauma etait
        // cible par la crise psychologique et declenchait l'alerte de rupture.
        private static HashSet<TraitDef> traumaTraitDefs;

        public static bool IsTraumaTrait(TraitDef def)
        {
            if (traumaTraitDefs == null)
            {
                traumaTraitDefs = new HashSet<TraitDef>();
                foreach (TraitDef t in DefDatabase<TraitDef>.AllDefsListForReading)
                {
                    if (t.defName.StartsWith("Trauma_")
                        && t != TraumaDefOf.Trauma_Empath && t != TraumaDefOf.Trauma_MadScience)
                        traumaTraitDefs.Add(t);
                }
            }
            return def != null && traumaTraitDefs.Contains(def);
        }

        // Cache famille -> conditions evenementielles (gauge None) + leur poids de tirage,
        // construit une fois (les Defs et leurs extensions sont immuables au runtime).
        private static Dictionary<TraumaCauseFamily, List<HediffDef>> conditionsByFamily;
        private static Dictionary<HediffDef, float> familyWeightByDef;

        private static void BuildFamilyMap()
        {
            conditionsByFamily = new Dictionary<TraumaCauseFamily, List<HediffDef>>();
            familyWeightByDef = new Dictionary<HediffDef, float>();
            foreach (HediffDef d in DefDatabase<HediffDef>.AllDefsListForReading)
            {
                ConditionExtension ext = d.GetModExtension<ConditionExtension>();
                if (ext == null || ext.gauge != AccumulationGauge.None) continue;
                if (!conditionsByFamily.TryGetValue(ext.causeFamily, out List<HediffDef> list))
                {
                    list = new List<HediffDef>();
                    conditionsByFamily[ext.causeFamily] = list;
                }
                list.Add(d);
                familyWeightByDef[d] = ext.familyWeight;
            }
        }

        // Candidats = famille demandee, canal evenementiel (gauge None), pas deja portee,
        // pas en periode blanche. Tirage pondere par familyWeight.
        private static HediffDef PickFromFamily(TraumaCauseFamily family, Pawn p)
        {
            if (conditionsByFamily == null) BuildFamilyMap();
            if (!conditionsByFamily.TryGetValue(family, out List<HediffDef> familyDefs) || familyDefs.Count == 0)
                return null;

            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();

            List<HediffDef> candidates = familyDefs
                .Where(d => !p.health.hediffSet.HasHediff(d))
                .Where(d => watcher == null || !watcher.IsOnCooldown(p, d))
                .ToList();

            if (candidates.Count == 0) return null;

            return candidates.RandomElementByWeight(d =>
                Mathf.Max(0.01f, familyWeightByDef[d]));
        }

    }

    // Froler la mort : choc subi (Famille 1).
    [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeDowned")]
    public static class Patch_MakeDowned
    {
        public static void Postfix(Pawn ___pawn)
        {
            // Mise au sol NON traumatique : anesthesie d'operation. Le pawn est volontairement
            // endormi (chirurgie), ce n'est pas un "frole la mort" -> on ne declenche rien.
            if (___pawn?.health?.hediffSet?.HasHediff(HediffDefOf.Anesthetic) == true) return;

            TraumaTriggers.TryTriggerFamily(___pawn, TraumaCauseFamily.AcuteShock,
                TraumaMod.Settings.nearDeathTraumaChance, "Trauma_Cause_NearDeath");
        }
    }

    // Sortir d'une crise mentale vanilla ne donne plus un trauma instantane : ca nourrit
    // la jauge de stress (les craquages repetes construisent l'anxiete sur la duree).
    [HarmonyPatch(typeof(MentalState), nameof(MentalState.PostEnd))]
    public static class Patch_MentalStatePostEnd
    {
        public static void Postfix(MentalState __instance)
        {
            Pawn p = __instance?.pawn;
            if (p == null || !p.IsColonist) return;
            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();
            watcher?.BumpStress(p);
            watcher?.OnMentalBreak(p);
        }
    }
}
