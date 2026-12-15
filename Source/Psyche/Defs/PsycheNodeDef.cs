using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Psyche
{
    // Ne stocke rien : calcule a la demande depuis les facettes, puis memoise.
    public class PsycheNodeDef : Def
    {
        public List<FacetWeight> weights = new List<FacetWeight>();

        public string lowLabel;

        public string highLabel;

        // -1 tant que la database ne l'a pas attribue.
        [Unsaved] public int storageIndex = -1;

        public float ResolveRaw(IPsycheFacetSource source)
        {
            float sum = 0f;
            List<FacetWeight> list = weights;
            for (int i = 0; i < list.Count; i++)
            {
                FacetWeight w = list[i];
                if (w.facet == null) continue;
                sum += source.GetFacet(w.facet) * w.weight;
            }
            return Mathf.Clamp(sum, -1f, 1f);
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
            if (weights == null || weights.Count == 0)
                yield return "PsycheNodeDef " + defName + " has no facet weights.";
        }
    }
}
