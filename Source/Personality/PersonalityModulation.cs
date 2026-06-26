using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Comment la personnalite (Module B) MORD sur le systeme A. Centralise tout le
    // tuning : un seul endroit pour regler l'effet des axes sur le gameplay.
    // Toutes les methodes sont null-safe : profil null (perso desactive) = neutre.
    public static class PersonalityModulation
    {
        // --- Seuils d'accumulation (Fragile emerge plus vite, Endurci plus lentement) ---
        private const float GlobalThreshold = 0.35f; // poids de la Resilience (tous canaux)
        private const float AxisThreshold = 0.25f;   // poids de l'axe specifique au canal
        private const float ThresholdMin = 0.5f;     // au plus 2x plus rapide
        private const float ThresholdMax = 1.8f;     // au plus 1.8x plus lent

        // --- Biais du jackpot vertu/affliction a la cristallisation ---
        private const float VirtueLift = 1.5f;       // amplitude du biais
        private const float VirtueMin = 0.02f;
        private const float VirtueMax = 0.6f;

        // --- Offset du seuil de rupture mentale (StatPart) ---
        // MentalBreakThreshold : plus BAS = plus solide (il faut etre plus miserable
        // pour craquer). Endurci abaisse, Volcanique releve.
        private const float BreakResil = 0.06f;
        private const float BreakTemper = 0.04f;
        private const float BreakClamp = 0.08f;

        // Multiplie le seuil d'accumulation d'une jauge. >1 = plus long a emerger.
        public static float AccumulationThresholdFactor(PersonalityProfile prof, AccumulationGauge gauge)
        {
            if (prof == null) return 1f;

            float f = 1f + prof.resilience * GlobalThreshold;
            switch (gauge)
            {
                case AccumulationGauge.Misery: f += prof.optimism * AxisThreshold; break;   // Lumineux resiste a la detresse
                case AccumulationGauge.Stress: f -= prof.temperament * AxisThreshold; break; // Volcanique craque plus vite
                case AccumulationGauge.Social: f -= prof.sociability * AxisThreshold; break; // Gregaire plus sensible a l'isolement
            }
            return Mathf.Clamp(f, ThresholdMin, ThresholdMax);
        }

        // Chance de vertu effective : un colon solide et lumineux a de vraies chances
        // de cristalliser en vertu plutot qu'en cicatrice.
        public static float VirtueChance(PersonalityProfile prof, float baseChance)
        {
            if (prof == null) return baseChance;
            float lift = (prof.resilience + prof.optimism) * 0.5f; // -1..+1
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

        // Offset applique a MentalBreakThreshold via le StatPart.
        public static float MentalBreakThresholdOffset(PersonalityProfile prof)
        {
            if (prof == null) return 0f;
            float off = (-prof.resilience * BreakResil) + (prof.temperament * BreakTemper);
            return Mathf.Clamp(off, -BreakClamp, BreakClamp);
        }
    }
}
