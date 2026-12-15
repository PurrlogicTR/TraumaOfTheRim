using System.Collections.Generic;
using Psyche;

namespace TraumaOfTheRim.Tests
{
    // Teste PsycheNodeDef.ResolveRaw sans CompPsyche ni Pawn. Facette inconnue : 0.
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
