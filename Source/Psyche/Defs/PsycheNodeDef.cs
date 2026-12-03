using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Psyche
{
    // Un node : la couche que TOUT le contenu lit. C'est un melange pondere de
    // facettes resolu en -1..+1. 35 nodes en Phase 1. Le node ne stocke rien : il se
    // calcule a la demande depuis les facettes du comp, puis est memoise (nodeCache).
    //
    // ResolveRaw fait le calcul brut ; le cache et l'API passent par PsycheNodeEngine.
    // Le Core est generique : aucun defName de node n'est code en dur en C#.
    public class PsycheNodeDef : Def
    {
        // Les facettes qui composent ce node et leurs poids. Somme des |poids| ~ 1.
        public List<FacetWeight> weights = new List<FacetWeight>();

        // Libelle du pole bas (resultat -> -1). Ex. "Naif".
        public string lowLabel;

        // Libelle du pole haut (resultat -> +1). Ex. "Paranoiaque".
        public string highLabel;

        // Index dense assigne au chargement (clef du nodeCache). -1 tant que la
        // database ne l'a pas attribue.
        [Unsaved] public int storageIndex = -1;

        // Calcule la valeur brute du node depuis un fournisseur de valeurs de facette.
        // Clamp(somme(facetValue * weight), -1, 1). Generique : ne connait aucun
        // defName, lit seulement les facettes declarees dans <weights>.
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
