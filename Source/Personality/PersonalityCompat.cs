using Psyche;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    public static class PersonalityCompat
    {
        // Index de stage du ThoughtDef : 0 forte affinite .. 3 clash fort.
        public const float StrongThreshold = 0.40f;
        public const float MildThreshold = 0.15f;

        public static float Score(Pawn a, Pawn b)
        {
            if (a == null || b == null) return 0f;
            float sum =
                a.Node(TraumaPsycheDefOf.Psyche_Node_Compassion) * b.Node(TraumaPsycheDefOf.Psyche_Node_Compassion)
                + a.Node(TraumaPsycheDefOf.Psyche_Node_Honesty) * b.Node(TraumaPsycheDefOf.Psyche_Node_Honesty)
                + a.Node(TraumaPsycheDefOf.Psyche_Node_Ambition) * b.Node(TraumaPsycheDefOf.Psyche_Node_Ambition);
            return Mathf.Clamp(sum / 3f, -1f, 1f);
        }

        // -1 : neutre, pas de pensee.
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
