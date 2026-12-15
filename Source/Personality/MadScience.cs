using UnityEngine;

namespace TraumaOfTheRim
{
    // Interrogatoire et therapie ne passent pas par OnSurgeonOperated : absents ici.
    public enum SurgeryOpKind { NeuralImplant, Lobotomy, Conditioning, Vivisection, Mutilation, Experiment }

    // Deux courbes separees : maitrise (taux de reussite) et folie (paliers du trait).
    public static class MadScience
    {
        public const int Tier1 = 5;
        public const int Tier2 = 12;
        public const int Tier3 = 25;

        public const float MasteryPerOp = 0.006f;
        public const float MasteryCap = 0.12f;

        // Par passage du watcher (~1 h) : environ une micro-crise tous les 10-11 jours.
        public const float Tier3BreakChancePerCheck = 0.004f;

        public const float BrutalGuiltFloor = -0.5f;

        public static int Corruption(SurgeryOpKind kind)
        {
            switch (kind)
            {
                case SurgeryOpKind.Lobotomy: return 2;
                case SurgeryOpKind.Vivisection: return 2;
                default: return 1;
            }
        }

        public static float EmpathyDelta(SurgeryOpKind kind)
        {
            switch (kind)
            {
                case SurgeryOpKind.NeuralImplant: return -0.02f;
                case SurgeryOpKind.Lobotomy: return -0.08f;
                case SurgeryOpKind.Conditioning: return -0.05f;
                case SurgeryOpKind.Vivisection: return -0.08f;
                case SurgeryOpKind.Mutilation: return -0.04f;
                case SurgeryOpKind.Experiment: return -0.03f;
                default: return 0f;
            }
        }

        public static int DegreeForOps(int ops)
        {
            if (ops >= Tier3) return 3;
            if (ops >= Tier2) return 2;
            if (ops >= Tier1) return 1;
            return 0;
        }

        public static float SurgeryMasteryBonus(int ops) =>
            Mathf.Min(MasteryCap, ops * MasteryPerOp);
    }
}
