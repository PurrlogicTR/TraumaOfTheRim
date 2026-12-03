using System.Collections.Generic;
using Verse;

namespace Psyche
{
    // Un gate : un trait OU un gene (a un degre donne) qui COMPRIME la plage d'une ou
    // plusieurs facettes lors du seeding, au lieu de fixer une valeur. Ex. Psychopath
    // pousse Compassion vers [-1..-0.8]. Deux psychopathes restent froids mais pas
    // identiques (la variance gaussienne survit dans la fenetre comprimee).
    //
    // Resolution : center +/- range autour duquel la valeur seedee est ramenee.
    // En cas de conflit sur une meme facette, le rang le plus haut gagne (rank).
    // A rang egal, les centres s'additionnent et la plus petite range l'emporte.
    // Les gates de GENE s'appliquent avant ceux de TRAIT (cf. PsycheSeeder).
    public class PsycheGateDef : Def
    {
        // defName du TraitDef cible (laisser vide si c'est un gene).
        public string trait;

        // Degre du trait cible (vanilla : -2..2). Ignore si gene.
        public int degree = 0;

        // defName du GeneDef cible (laisser vide si c'est un trait). Prioritaire
        // conceptuellement : applique avant les traits.
        public string gene;

        // Les compressions de facette portees par ce gate.
        public List<GateEntry> facets = new List<GateEntry>();

        // Vrai si ce gate cible un gene (et non un trait).
        public bool IsGene => !gene.NullOrEmpty();

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
            if (trait.NullOrEmpty() && gene.NullOrEmpty())
                yield return "PsycheGateDef " + defName + " targets neither a trait nor a gene.";
            if (facets == null || facets.Count == 0)
                yield return "PsycheGateDef " + defName + " has no facet gates.";
        }
    }

    // Une compression de facette : centre l'intervalle autorise sur 'center' avec une
    // demi-largeur 'range', a la priorite 'rank'. Tout en -1..1.
    //   center=-0.9 range=0.1 -> la facette est ramenee dans [-1..-0.8].
    public class GateEntry
    {
        public PsycheFacetDef facet;
        public float center = 0f;
        public float range = 0.25f;
        public int rank = 0;

        public GateEntry()
        {
        }

        public GateEntry(PsycheFacetDef facet, float center, float range, int rank = 0)
        {
            this.facet = facet;
            this.center = center;
            this.range = range;
            this.rank = rank;
        }
    }
}
