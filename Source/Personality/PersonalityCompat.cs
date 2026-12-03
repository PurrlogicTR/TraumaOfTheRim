using Psyche;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Compatibilite de personnalite entre deux colons, basee sur les 3 nodes "caractere"
    // (Compassion, Honnetete, Ambition). Proches s'apprecient, opposes clashent.
    // Lit les nodes du Core (cache) ; aucun stockage propre.
    public static class PersonalityCompat
    {
        // Buckets de score -> index de stage de la pensee sociale (voir ThoughtDef).
        // 0 = forte affinite, 1 = affinite, 2 = friction, 3 = clash fort.
        public const float StrongThreshold = 0.40f;
        public const float MildThreshold = 0.15f;

        // Score net -1..+1. Produit des valeurs par node : meme signe & forts -> +,
        // signes opposes -> -, l'un neutre -> ~0. Moyenne sur les 3 nodes.
        public static float Score(Pawn a, Pawn b)
        {
            if (a == null || b == null) return 0f;
            float sum =
                a.Node(TraumaPsycheDefOf.Psyche_Node_Compassion) * b.Node(TraumaPsycheDefOf.Psyche_Node_Compassion)
                + a.Node(TraumaPsycheDefOf.Psyche_Node_Honesty) * b.Node(TraumaPsycheDefOf.Psyche_Node_Honesty)
                + a.Node(TraumaPsycheDefOf.Psyche_Node_Ambition) * b.Node(TraumaPsycheDefOf.Psyche_Node_Ambition);
            return Mathf.Clamp(sum / 3f, -1f, 1f);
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
