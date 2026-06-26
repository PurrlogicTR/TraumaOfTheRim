using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Identite / classification d'une condition mentale, posee sur le HediffDef
    // via <modExtensions>. Lue par PLUSIEURS systemes sans instance de comp :
    //   - HediffComp_Trauma (cristallisation : quel trait, quel degre)
    //   - la pharmacologie (drugTags : quels medocs aident/aggravent)
    //   - l'onglet Psyche (conditionCategory : regroupement d'affichage)
    // Acces : hediffDef.GetModExtension<ConditionExtension>().
    public class ConditionExtension : DefModExtension
    {
        // Regroupement / libelle de famille dans l'onglet Psyche.
        public string conditionCategory = "Trauma";

        // --- Modele causal (Module A) ---------------------------------------
        // Cause primaire : par quel canal cette condition peut surgir.
        public TraumaCauseFamily causeFamily = TraumaCauseFamily.AcuteShock;

        // Poids de tirage RELATIF a l'interieur de sa famille (canal evenementiel).
        // Plus haut = plus probable quand un choc de cette famille survient.
        public float familyWeight = 1f;

        // Jauge d'accumulation qui fait emerger cette condition (canal chronique).
        // None = la condition ne passe pas par le moteur d'accumulation.
        public AccumulationGauge gauge = AccumulationGauge.None;

        // Seuil de jauge a franchir pour declencher, exprime en JOURS de pression.
        // Valeur de base data-driven ; la couche personnalite (B) viendra appliquer
        // un facteur runtime par-dessus, sans modifier ce Def.
        public float accumulationThreshold = 7f;

        // Si vrai, cette condition (typiquement Famille AcuteShock) peut degenerer en
        // dissociation quand elle atteint le stade severe sans soin, au lieu de
        // cristalliser directement en trait. Cree une chaine de consequences.
        public bool canDegenerateToDissociation = false;

        // Icone optionnelle de la condition (texPath sous Textures/). Placeholder si absent.
        // A remplir quand les logos de maladie seront generes.
        public string iconPath;

        // Familles de medicaments qui agissent sur cette condition (matching +/-).
        public List<string> drugTags = new List<string>();

        // Cristallisation : outcome selon la polarite tiree par le comp.
        public TraitDef positiveTrait;
        public int positiveDegree = 1;
        public TraitDef negativeTrait;
        public int negativeDegree = -1;

        // Pharmacologie : produits (par ChemicalDef) qui ALLEGENT ou AGGRAVENT
        // cette condition. Lu par IngestionOutcomeDoer_TraumaModulate (Module pharmaco)
        // et par l'onglet Psyche pour afficher les + et les -.
        public List<ChemicalDef> helpedByChemicals = new List<ChemicalDef>();
        public List<ChemicalDef> worsenedByChemicals = new List<ChemicalDef>();
    }
}
