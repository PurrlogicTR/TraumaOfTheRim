using Verse;

namespace Psyche
{
    // Hygiene de cache au niveau partie. Sa seule responsabilite : vider le lookup
    // statique (thingIDNumber -> comp) au chargement/demarrage d'une partie, car les
    // thingIDNumber d'un monde ne valent rien dans un autre. AUCUN tick.
    //
    // Auto-enregistre : RimWorld instancie tout GameComponent dont le constructeur
    // (Game) existe, via le <li> minimal en XML ou par reflexion selon la config du
    // mod. Pour le Core extractible, on le declarera en XML Defs/.
    public class PsycheGameComponent : GameComponent
    {
        // Construit avec la partie, avant le chargement des pions. LoadedGame arrive trop
        // tard : un acces pendant le chargement (stat, humeur) retrouvait le comp d'un pion
        // de la partie precedente au meme thingIDNumber, cas courant en rechargeant une
        // sauvegarde de la meme colonie.
        public PsycheGameComponent(Game game)
        {
            PsycheCache.Clear();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            PsycheCache.Clear();
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            PsycheCache.Clear();
        }
    }
}
