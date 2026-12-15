using Verse;

namespace Psyche
{
    // Vide le lookup de PsycheCache : les thingIDNumber d'un monde ne valent rien dans un autre.
    public class PsycheGameComponent : GameComponent
    {
        // Dans le ctor, pas LoadedGame (trop tard) : un acces pendant le chargement retrouvait
        // le comp d'un pion de la partie precedente au meme thingIDNumber.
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
