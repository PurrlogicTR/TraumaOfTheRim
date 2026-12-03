using System.Collections.Generic;
using Psyche;

namespace TraumaOfTheRim.Tests
{
    // Faux fournisseur de valeurs de facette pour tester PsycheNodeDef.ResolveRaw sans
    // CompPsyche ni Pawn. C'est exactement l'usage prevu par l'interface
    // IPsycheFacetSource (cf. son commentaire dans le Core : "facilite les tests : un
    // faux source suffit"). Une facette inconnue renvoie 0.
    public sealed class FakeFacetSource : IPsycheFacetSource
    {
        private readonly Dictionary<PsycheFacetDef, float> values =
            new Dictionary<PsycheFacetDef, float>();

        public FakeFacetSource Set(PsycheFacetDef facet, float value)
        {
            values[facet] = value;
            return this;
        }

        public float GetFacet(PsycheFacetDef facet)
        {
            if (facet != null && values.TryGetValue(facet, out float v)) return v;
            return 0f;
        }
    }
}
