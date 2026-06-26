using UnityEngine;

namespace TraumaOfTheRim
{
    // Compatibilite de personnalite entre deux colons (Module C), basee sur les 3
    // dimensions psychologiques. Mecanique choisie : proches s'apprecient, opposes clashent.
    public static class PersonalityCompat
    {
        private static readonly PsychDimension[] Dims =
        {
            PsychDimension.Empathy,
            PsychDimension.Honesty,
            PsychDimension.Ambition
        };

        // Buckets de score -> index de stage de la pensee sociale (voir ThoughtDef).
        // 0 = forte affinite, 1 = affinite, 2 = friction, 3 = clash fort.
        public const float StrongThreshold = 0.40f;
        public const float MildThreshold = 0.15f;

        // Score net -1..+1. Produit des valeurs par dimension : meme signe & forts -> +,
        // signes opposes -> -, l'un neutre -> ~0. Moyenne sur les 3 dimensions.
        public static float Score(PersonalityProfile a, PersonalityProfile b)
        {
            if (a == null || b == null) return 0f;
            float sum = 0f;
            for (int i = 0; i < Dims.Length; i++)
            {
                sum += a.GetDim(Dims[i]) * b.GetDim(Dims[i]);
            }
            return Mathf.Clamp(sum / Dims.Length, -1f, 1f);
        }

        // Index de stage (0..3) selon le score, ou -1 si neutre (pas de pensee).
        public static int StageFor(float score)
        {
            if (score >= StrongThreshold) return 0;
            if (score >= MildThreshold) return 1;
            if (score <= -StrongThreshold) return 3;
            if (score <= -MildThreshold) return 2;
            return -1;
        }
    }
}
