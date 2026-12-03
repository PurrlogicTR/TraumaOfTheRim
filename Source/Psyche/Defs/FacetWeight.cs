using Verse;

namespace Psyche
{
    // Paire <facette, poids> : la brique d'un PsycheNodeDef. Un node est une somme
    // ponderee de facettes. Convention de tuning : la somme des |poids| d'un node
    // vaut 1 (le Core l'avertit sinon, sans bloquer). Un poids negatif inverse le
    // pole de la facette dans le melange.
    //
    // Format XML attendu (CustomLoad via les champs publics) :
    //   <li><facet>Psyche_Facet_Compassion</facet><weight>0.6</weight></li>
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
