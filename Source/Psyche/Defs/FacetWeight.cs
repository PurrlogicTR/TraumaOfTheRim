using Verse;

namespace Psyche
{
    // Convention : somme des |poids| d'un node = 1 (avertissement sinon) ; poids negatif = pole inverse.
    // XML : <li><facet>Psyche_Facet_Compassion</facet><weight>0.6</weight></li>
    public class FacetWeight
    {
        public PsycheFacetDef facet;
        public float weight = 1f;

        public FacetWeight()
        {
        }

        public FacetWeight(PsycheFacetDef facet, float weight)
        {
            this.facet = facet;
            this.weight = weight;
        }
    }
}
