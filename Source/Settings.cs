using Verse;

namespace TraumaOfTheRim
{
    // Stocke les options du mod. ExposeData est appele par le Scribe pour lire
    // ET ecrire le fichier de config :
    //   .../LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/Config/Mod_fandeline.traumaoftherim_TraumaSettings.xml
    public class TraumaSettings : ModSettings
    {
        // Chance qu'un trauma soit un jackpot-rare (vertu) plutot qu'une cicatrice. 0..1.
        public float virtueChance = 0.12f;
        // Delai en jours avant qu'un trauma aigu cristallise en trait permanent.
        public float crystallizeDays = 7f;
        // Active le palier de crise d'automutilation (cadre mature, rare). Desactive,
        // l'etat mental Trauma_SelfHarmCrisis se termine immediatement sans blessure :
        // le reste du systeme reste fonctionnel pour les joueurs sensibles.
        public bool enableSelfHarm = true;
        // Chance qu'un trauma surgisse apres avoir frole la mort (mis a terre). 0..1.
        public float nearDeathTraumaChance = 0.15f;
        // Chance qu'un colon de la faction joueur naisse avec une predisposition
        // bipolaire (Famille innee, jamais acquise en jeu). 0..1.
        public float innateBipolarChance = 0.02f;
        // Active la couche personnalite (Module B) : 4 axes qui derivent avec le vecu
        // et s'affichent dans l'onglet Psyche. Desactive, aucun profil n'est genere.
        public bool enablePersonality = true;

        public override void ExposeData()
        {
            // 3e argument = valeur par defaut si la cle est absente.
            Scribe_Values.Look(ref virtueChance, "virtueChance", 0.12f);
            Scribe_Values.Look(ref crystallizeDays, "crystallizeDays", 7f);
            Scribe_Values.Look(ref enableSelfHarm, "enableSelfHarm", true);
            Scribe_Values.Look(ref nearDeathTraumaChance, "nearDeathTraumaChance", 0.15f);
            Scribe_Values.Look(ref innateBipolarChance, "innateBipolarChance", 0.02f);
            Scribe_Values.Look(ref enablePersonality, "enablePersonality", true);
            base.ExposeData();
        }
    }
}
