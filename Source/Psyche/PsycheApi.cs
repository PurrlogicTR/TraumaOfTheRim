using UnityEngine;
using Verse;

namespace Psyche
{
    // Surface publique stable et versionnee du Core. Extensions sur Pawn pour la
    // lecture/mutation, le tout passant par le lookup O(1) (PsycheCache). Aucun
    // consumer ne touche au storage directement.
    //
    //   float f = pawn.Facet(facetDef);     // -1..1
    //   float n = pawn.Node(nodeDef);       // -1..1, cache
    //   bool has = pawn.HasPsyche();
    //   CompPsyche c = pawn.Psyche();
    //   pawn.Mutate(facetDef, -0.08f, correlated: true);
    //   float v = pawn.Evaluate(formulaId); // formule custom, cache
    public static class PsycheApi
    {
        // Version de l'API. A figer des publication ; incrementer sur changement
        // contractuel. Permet aux addons de verifier la compat.
        public const int Version = 1;

        // Seuil d'entree en "zone extreme" d'une facette (|valeur| >= seuil) pour
        // l'evenement OnFacetExtreme. Constante de tuning, pas hardcode de contenu.
        public const float ExtremeThreshold = 0.85f;

        // Fraction de la derive correlee appliquee aux autres facettes de la dimension.
        public const float CorrelatedFraction = 0.10f;

        // --- Lecture --------------------------------------------------------

        public static CompPsyche Psyche(this Pawn pawn) => PsycheCache.Get(pawn);

        public static bool HasPsyche(this Pawn pawn) => PsycheCache.Get(pawn) != null;

        // Valeur d'une facette (-1..1). 0 si le pion n'a pas de psyche.
        public static float Facet(this Pawn pawn, PsycheFacetDef facet)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return comp != null ? comp.GetFacet(facet) : 0f;
        }

        // Valeur d'un node (-1..1), memoisee. 0 si le pion n'a pas de psyche.
        public static float Node(this Pawn pawn, PsycheNodeDef node)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return comp != null ? comp.NodeValue(node) : 0f;
        }

        // Resultat d'une formule custom enregistree (cache par comp).
        public static float Evaluate(this Pawn pawn, int formulaId)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return comp != null ? comp.EvaluateFormula(formulaId) : 0f;
        }

        // --- Mutation -------------------------------------------------------

        // Decale une facette de 'delta' (clampe -1..1). Si correlated, applique un nudge
        // de 10% du delta aux 2 autres facettes de la meme dimension (derive OCEAN-like).
        // Invalide les caches, leve OnMutate, et leve OnFacetExtreme au franchissement.
        // Retourne le delta net effectivement applique a la facette ciblee.
        public static float Mutate(this Pawn pawn, PsycheFacetDef facet, float delta, bool correlated = false)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            return MutateComp(comp, pawn, facet, delta, correlated);
        }

        // Variante directe sur le comp (utile en interne / quand le comp est deja en main).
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

                // Hysteresis : ne notifie qu'a l'entree en zone extreme.
                int pole = comp.ConsumeExtremeCrossing(idx, after, ExtremeThreshold);
                if (pole != 0)
                {
                    PsycheEvents.RaiseFacetExtreme(pawn, facet, pole);
                }
            }
            return applied;
        }

        // Pousse les 2 autres facettes de la dimension de 'nudge'. Generique : lit la
        // composition de la dimension depuis la database, aucun defName en dur.
        // Les soeurs passent par le MEME contrat d'evenements que la facette cible
        // (OnMutate + hysteresis OnFacetExtreme) : sans ca, tout abonne etait aveugle
        // aux changements portes par la derive correlee (finding review, audit).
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
