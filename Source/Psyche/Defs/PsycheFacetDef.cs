using System.Collections.Generic;
using Verse;

namespace Psyche
{
    // Une facette : l'unite de stockage atomique de la personnalite (-1..+1).
    // 18 facettes = 6 dimensions x 3. Chaque facette declare ses deux poles (FR/EN
    // gerees par les <label> de traduction cote XML via les keys) et sa dimension
    // parente. Le Core resout l'index de stockage par l'ordre d'enregistrement des
    // PsycheFacetDef (voir PsycheDatabase) ; aucun defName n'est code en dur.
    public class PsycheFacetDef : Def
    {
        // Dimension parente. Sert a la derive correlee et au seeding clustere.
        // Si la dimension declare deja ce facet dans sa liste, ce champ peut etre
        // laisse vide : la database croise les deux sens.
        public PsycheDimensionDef dimension;

        // Libelle du pole bas (valeur -> -1). Ex. "Froid" / "Callous".
        public string lowLabel;

        // Libelle du pole haut (valeur -> +1). Ex. "Compatissant" / "Compassionate".
        public string highLabel;

        // Index de stockage assigne au chargement (position dans le tableau de floats
        // du CompPsyche). -1 tant que la database ne l'a pas attribue.
        [Unsaved] public int storageIndex = -1;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
        }
    }
}
