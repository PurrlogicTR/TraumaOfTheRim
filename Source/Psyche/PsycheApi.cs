using UnityEngine;
using Verse;

namespace Psyche
{
    // Surface publique stable du Core ; aucun consumer ne touche au storage directement.
    public static class PsycheApi
    {
        // A incrementer sur changement contractuel : les addons verifient la compat.
        public const int Version = 1;

        // Seuil de |valeur| d'entree en zone extreme (OnFacetExtreme).
        public const float ExtremeThreshold = 0.85f;

        // Fraction de la derive correlee appliquee aux autres facettes de la dimension.
        public const float CorrelatedFraction = 0.10f;

        public static CompPsyche Psyche(this Pawn pawn) => PsycheCache.Get(pawn);

        public static bool HasPsyche(this Pawn pawn) => PsycheCache.Get(pawn) != null;

        // -1..1, 0 si le pion n'a pas de psyche.
        public static float Facet(this Pawn pawn, PsycheFacetDef facet)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return comp != null ? comp.GetFacet(facet) : 0f;
        }

        // -1..1 memoise, 0 si le pion n'a pas de psyche.
        public static float Node(this Pawn pawn, PsycheNodeDef node)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return comp != null ? comp.NodeValue(node) : 0f;
        }

        // Formule custom enregistree (PsycheFormulas), cache par comp.
        public static float Evaluate(this Pawn pawn, int formulaId)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return comp != null ? comp.EvaluateFormula(formulaId) : 0f;
        }

        // Clampe -1..1 ; si correlated, 10% du delta sur les soeurs de la dimension.
        // Leve OnMutate et OnFacetExtreme ; retourne le delta net applique.
        public static float Mutate(this Pawn pawn, PsycheFacetDef facet, float delta, bool correlated = false)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return MutateComp(comp, pawn, facet, delta, correlated);
        }

        public static float Mutate(this CompPsyche comp, PsycheFacetDef facet, float delta, bool correlated = false)
        {
            return MutateComp(comp, comp != null ? comp.Pawn : null, facet, delta, correlated);
        }

        private static float MutateComp(CompPsyche comp, Pawn pawn, PsycheFacetDef facet, float delta, bool correlated)
        {
            if (comp == null || facet == null) return 0f;
            comp.EnsureSeeded();

            int idx = facet.storageIndex;
            if (idx < 0) return 0f;

            float before = comp.GetFacetRaw(idx);
            float after = Mathf.Clamp(before + delta, -1f, 1f);
            float applied = after - before;
            bool changed = comp.SetFacetRaw(idx, after);

            if (correlated && applied != 0f)
            {
                ApplyCorrelatedNudge(comp, pawn, idx, applied * CorrelatedFraction);
            }

            if (changed)
            {
                comp.DirtyCache();
                PsycheEvents.RaiseMutate(pawn, facet, applied);

                int pole = comp.ConsumeExtremeCrossing(idx, after, ExtremeThreshold);
                if (pole != 0)
                {
                    PsycheEvents.RaiseFacetExtreme(pawn, facet, pole);
                }
            }
            return applied;
        }

        // Les soeurs suivent le meme contrat d'evenements que la cible, sinon les abonnes
        // ratent la derive correlee.
        private static void ApplyCorrelatedNudge(CompPsyche comp, Pawn pawn, int targetIdx, float nudge)
        {
            if (nudge == 0f) return;
            int dim = PsycheDatabase.FacetDimensionOfIndex[targetIdx];
            if (dim < 0) return;
            int[] indices = PsycheDatabase.DimensionFacetIndices[dim];
            for (int i = 0; i < indices.Length; i++)
            {
                int j = indices[i];
                if (j == targetIdx) continue;
                float before = comp.GetFacetRaw(j);
                float after = Mathf.Clamp(before + nudge, -1f, 1f);
                if (!comp.SetFacetRaw(j, after)) continue;

                PsycheFacetDef sibling = j < PsycheDatabase.Facets.Count ? PsycheDatabase.Facets[j] : null;
                if (sibling == null) continue;
                PsycheEvents.RaiseMutate(pawn, sibling, after - before);
                int pole = comp.ConsumeExtremeCrossing(j, after, ExtremeThreshold);
                if (pole != 0)
                {
                    PsycheEvents.RaiseFacetExtreme(pawn, sibling, pole);
                }
            }
        }
    }
}
