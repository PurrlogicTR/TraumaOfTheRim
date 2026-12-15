using System.Collections.Generic;
using Verse;

namespace Psyche
{
    public class PsycheFacetDef : Def
    {
        // Optionnel si la dimension liste deja cette facette : la database croise les deux sens.
        public PsycheDimensionDef dimension;

        public string lowLabel;

        public string highLabel;

        // -1 tant que la database ne l'a pas attribue.
        [Unsaved] public int storageIndex = -1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
        }
    }
}
