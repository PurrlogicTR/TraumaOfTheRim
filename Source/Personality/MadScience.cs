using UnityEngine;

namespace TraumaOfTheRim
{
    // Type d'operation du mod qui marque le chirurgien (Mad Scientist).
    // (Interrogatoire = tabassage hors-chirurgie ; therapie = job au bureau : ni l'un ni
    // l'autre ne passe par OnSurgeonOperated, donc absents de cet enum.)
    public enum SurgeryOpKind { NeuralImplant, Lobotomy, Conditioning, Vivisection, Mutilation, Experiment }

    // Module D : l'arc "Mad Scientist". Realiser nos operations sombres laisse une marque
    // sur le chirurgien. Deux courbes SEPAREES :
    //   - Maitrise : montee lisse et plafonnee du taux de reussite (StatPart_SurgeonMastery).
    //   - Folie    : paliers d'operations qui cristallisent le trait Trauma_MadScience
    //                (degres 1/2/3) ET poussent l'Empathie vers le bas (lien Module C).
    // Pensee voulue : net recompensant. Le cout reste social + de rares micro-crises au degre 3.
    public static class MadScience
    {
        // Paliers d'operations cumulees -> degre du trait.
        public const int Tier1 = 5;
        public const int Tier2 = 12;
        public const int Tier3 = 25;

        // Maitrise : bonus additif sur MedicalSurgerySuccessChance = opsDone * step, plafonne.
        public const float MasteryPerOp = 0.006f;
        public const float MasteryCap = 0.12f;

        // Degre 3 : micro-crise LEGERE et rare. Chance par passage du watcher (~1 h de jeu).
        // ~0.004 sur 24 passages/jour = environ une micro-crise tous les 10-11 jours.
        public const float Tier3BreakChancePerCheck = 0.004f;

        // Au-dessus de ce seuil d'empathie, le chirurgien culpabilise encore des ops sombres.
        // En dessous (endurci/brutal), le remords s'eteint : "au debut ca te hante, puis non".
        public const float BrutalGuiltFloor = -0.5f;

        // Corruption ajoutee a opsDone par type d'op.
        public static int Corruption(SurgeryOpKind kind)
        {
            switch (kind)
            {
                case SurgeryOpKind.Lobotomy: return 2;
                case SurgeryOpKind.Vivisection: return 2;
                default: return 1; // NeuralImplant, Conditioning, Mutilation, Experiment
            }
        }

        // Derive d'empathie par op : la torture/vivisection endurcit fort, le reste un peu.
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

        // Degre du trait (0 = aucun) pour un total d'operations donne.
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
