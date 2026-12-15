using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Lue sans instance de comp par la cristallisation, la pharmacologie et l'onglet Psyche.
    public class ConditionExtension : DefModExtension
    {
        public string conditionCategory = "Trauma";

        public TraumaCauseFamily causeFamily = TraumaCauseFamily.AcuteShock;

        // Poids relatif a l'interieur de la famille causale.
        public float familyWeight = 1f;

        // None : la condition ne passe pas par le moteur d'accumulation.
        public AccumulationGauge gauge = AccumulationGauge.None;

        // En jours de pression ; la personnalite applique un facteur au runtime.
        public float accumulationThreshold = 7f;

        // Au stade severe sans soin, degenere en dissociation au lieu de cristalliser.
        public bool canDegenerateToDissociation = false;

        // texPath sous Textures/ ; placeholder si absent.
        public string iconPath;

        public List<string> drugTags = new List<string>();

        public TraitDef positiveTrait;
        public int positiveDegree = 1;
        public TraitDef negativeTrait;
        public int negativeDegree = -1;

        // worsenedByChemicals reste chargeable pour les anciens patchs XML, mais est ignore.
        public List<ChemicalDef> helpedByChemicals = new List<ChemicalDef>();
        public List<ChemicalDef> worsenedByChemicals = new List<ChemicalDef>();
    }
}
