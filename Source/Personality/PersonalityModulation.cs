using Psyche;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Comment la psyche (Core Psyche) MORD sur le systeme trauma (A). Centralise tout le
    // tuning : un seul endroit pour regler l'effet des nodes sur le gameplay.
    // Lit les NODES du Core (cache, no-tick) au lieu des anciens 4 axes. Null-safe :
    // pion sans psyche / perso desactivee = neutre.
    public static class PersonalityModulation
    {
        // |valeur| >= ce seuil = pole marque (tag UI, aura). Aligne sur l'ancien comportement.
        public const float NodePoleThreshold = 0.6f;

        // --- Seuils d'accumulation (Fragile emerge plus vite, Endurci plus lentement) ---
        private const float GlobalThreshold = 0.35f; // poids de la ResistanceChoc (tous canaux)
        private const float AxisThreshold = 0.25f;   // poids du node specifique au canal
        private const float ThresholdMin = 0.5f;     // au plus 2x plus rapide
        private const float ThresholdMax = 1.8f;     // au plus 1.8x plus lent

        // --- Biais du jackpot vertu/affliction a la cristallisation ---
        private const float VirtueLift = 1.5f;       // amplitude du biais
        private const float VirtueMin = 0.02f;
        private const float VirtueMax = 0.6f;

        // --- Offset du seuil de rupture mentale (StatPart) ---
        // MentalBreakThreshold : plus BAS = plus solide (il faut etre plus miserable
        // pour craquer). Stable/Endurci abaisse, Instable/Fragile releve.
        private const float BreakStability = 0.05f;
        private const float BreakResist = 0.03f;
        private const float BreakClamp = 0.08f;

        // Pole marque d'une valeur de node (-1, 0, +1) selon le seuil.
        public static int Pole(float nodeValue)
        {
            if (nodeValue >= NodePoleThreshold) return 1;
            if (nodeValue <= -NodePoleThreshold) return -1;
            return 0;
        }

        // Multiplie le seuil d'accumulation d'une jauge. >1 = plus long a emerger.
        public static float AccumulationThresholdFactor(Pawn p, AccumulationGauge gauge)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return 1f;

            float f = 1f + p.Node(TraumaPsycheDefOf.Psyche_Node_ShockResistance) * GlobalThreshold;
            switch (gauge)
            {
                // Lumineux resiste a la detresse.
                case AccumulationGauge.Misery:
                    f += p.Node(TraumaPsycheDefOf.Psyche_Node_Optimism) * AxisThreshold; break;
                // Colerique craque plus vite.
                case AccumulationGauge.Stress:
                    f -= p.Node(TraumaPsycheDefOf.Psyche_Node_Irritability) * AxisThreshold; break;
                // Sociable plus sensible a l'isolement.
                case AccumulationGauge.Social:
                    f -= p.Facet(TraumaPsycheDefOf.Psyche_Facet_Sociability) * AxisThreshold; break;
            }
            return Mathf.Clamp(f, ThresholdMin, ThresholdMax);
        }

        // Chance de vertu effective : un colon endurci et lumineux a de vraies chances
        // de cristalliser en vertu plutot qu'en cicatrice.
        public static float VirtueChance(Pawn p, float baseChance)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return baseChance;
            float lift = (p.Node(TraumaPsycheDefOf.Psyche_Node_ShockResistance)
                          + p.Node(TraumaPsycheDefOf.Psyche_Node_Optimism)) * 0.5f; // -1..+1
            return Mathf.Clamp(baseChance * (1f + lift * VirtueLift), VirtueMin, VirtueMax);
        }

        // Un colon est sujet a la personnalite s'il est un humanlike adulte de la
        // colonie. La garde adulte exclut les enfants/bebes (Biotech) : sans Biotech
        // tout le monde est adulte, donc zero changement de comportement.
        public static bool IsSubject(Pawn p) =>
            TraumaMod.Settings.enablePersonality
            && p != null && p.RaceProps != null && p.RaceProps.Humanlike
            && p.RaceProps.IsFlesh                 // exclut androides/mecanoides (non-charnel)
            && p.story != null && p.IsColonist && p.DevelopmentalStage.Adult();

        // Offset applique a MentalBreakThreshold via le StatPart. Stable + Endurci =
        // plus solide (seuil abaisse). Lit Stabilite (poids majeur) + ResistanceChoc.
        public static float MentalBreakThresholdOffset(Pawn p)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return 0f;
            float off = -(p.Node(TraumaPsycheDefOf.Psyche_Node_Stability) * BreakStability
                          + p.Node(TraumaPsycheDefOf.Psyche_Node_ShockResistance) * BreakResist);
            return Mathf.Clamp(off, -BreakClamp, BreakClamp);
        }
    }
}
