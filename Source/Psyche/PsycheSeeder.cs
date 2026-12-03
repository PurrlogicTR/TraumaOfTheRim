using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Psyche
{
    // Generation paresseuse de la personnalite, au premier acces du comp.
    //
    // 1) Base correlee : une moyenne gaussienne par DIMENSION, puis chaque facette =
    //    Gaussian(moyenneDim, sigma) clampee -1..1. Les facettes d'une meme dimension
    //    cluster -> variance realiste (un extraverti l'est sur ses 3 facettes).
    // 2) Gates : les traits/genes du pion COMPRIMENT la plage d'une facette (center +/-
    //    range) au lieu de la fixer. La valeur seedee est ramenee dans la fenetre, en
    //    preservant sa position relative -> deux psychopathes froids mais distincts.
    //    Genes d'abord, traits par-dessus. A conflit, le rang le plus haut gagne ;
    //    a rang egal, centres additionnes et plus petite range.
    //
    // Generique : aucune facette/node/trait n'est code en dur ; tout vient des Defs.
    public static class PsycheSeeder
    {
        private const float DefaultSigma = 0.30f;
        // Borne de la moyenne de dimension : on evite de partir trop pres des extremes
        // pour garder de la variance dans les deux sens.
        private const float DimMeanRange = 0.35f;

        public static void Seed(CompPsyche comp, float[] facets)
        {
            int n = PsycheDatabase.FacetCount;
            if (facets == null || facets.Length < n) return;

            Pawn pawn = comp.Pawn;

            // Tirage deterministe par pion : meme pion -> meme base (re-seed stable).
            Rand.PushState(SeedFor(pawn));
            try
            {
                RollBase(facets);
                ApplyGates(pawn, facets);
            }
            finally
            {
                Rand.PopState();
            }
        }

        // --- 1) Base gaussienne clusteree par dimension ---------------------
        private static void RollBase(float[] facets)
        {
            List<PsycheDimensionDef> dims = PsycheDatabase.Dimensions;
            for (int d = 0; d < dims.Count; d++)
            {
                int[] indices = PsycheDatabase.DimensionFacetIndices[d];
                float sigma = dims[d].seedSigma > 0f ? dims[d].seedSigma : DefaultSigma;
                float dimMean = Rand.Range(-DimMeanRange, DimMeanRange);
                for (int i = 0; i < indices.Length; i++)
                {
                    facets[indices[i]] = ClampedGaussian(dimMean, sigma);
                }
            }
            // Facettes orphelines (sans dimension declaree) : tirage centre simple.
            for (int i = 0; i < facets.Length; i++)
            {
                if (PsycheDatabase.FacetDimensionOfIndex[i] < 0)
                {
                    facets[i] = ClampedGaussian(0f, DefaultSigma);
                }
            }
        }

        private static float ClampedGaussian(float mean, float sigma)
        {
            float v = Rand.Gaussian(mean, sigma);
            return Mathf.Clamp(v, -1f, 1f);
        }

        // --- 2) Compression par gates --------------------------------------
        private static void ApplyGates(Pawn pawn, float[] facets)
        {
            // Accumulateur par index de facette : on combine genes puis traits selon
            // le rang, et on en derive une fenetre (low, high).
            Dictionary<int, GateAccum> acc = new Dictionary<int, GateAccum>();

            // Genes d'abord.
            if (pawn?.genes != null)
            {
                foreach (Gene gene in pawn.genes.GenesListForReading)
                {
                    if (gene == null || !gene.Active || gene.def == null) continue;
                    if (PsycheDatabase.GeneGates.TryGetValue(gene.def.shortHash, out List<GateEntry> entries))
                    {
                        Accumulate(acc, entries);
                    }
                }
            }

            // Traits par-dessus (ecrasent les genes a rang superieur).
            if (pawn?.story?.traits != null)
            {
                foreach (Trait trait in pawn.story.traits.allTraits)
                {
                    if (trait == null || trait.Suppressed || trait.def == null) continue;
                    int key = PsycheDatabase.TraitKey(trait.def.shortHash, trait.Degree);
                    if (PsycheDatabase.TraitGates.TryGetValue(key, out List<GateEntry> entries))
                    {
                        Accumulate(acc, entries);
                    }
                }
            }

            // Application : ramene chaque facette gatee dans sa fenetre comprimee.
            foreach (KeyValuePair<int, GateAccum> kvp in acc)
            {
                int idx = kvp.Key;
                if (idx < 0 || idx >= facets.Length) continue;
                GateAccum a = kvp.Value;
                float low = Mathf.Clamp(a.Center - a.Range, -1f, 1f);
                float high = Mathf.Clamp(a.Center + a.Range, -1f, 1f);
                facets[idx] = CompressInto(facets[idx], low, high);
            }
        }

        // Fusionne une liste d'entrees de gate dans l'accumulateur, en respectant le
        // rang (plus haut gagne ; a egalite, centres combines et plus petite range).
        private static void Accumulate(Dictionary<int, GateAccum> acc, List<GateEntry> entries)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                GateEntry e = entries[i];
                if (e.facet == null) continue;
                int idx = e.facet.storageIndex;
                if (idx < 0) continue;

                if (!acc.TryGetValue(idx, out GateAccum a))
                {
                    acc[idx] = new GateAccum(e.center, e.range, e.rank);
                    continue;
                }

                if (e.rank > a.Rank)
                {
                    // Rang superieur : remplace tout.
                    acc[idx] = new GateAccum(e.center, e.range, e.rank);
                }
                else if (e.rank == a.Rank)
                {
                    // Meme rang : on combine. Centres additionnes (clampes), plus
                    // petite range (la contrainte la plus serree gagne).
                    float center = Mathf.Clamp(a.Center + e.center, -1f, 1f);
                    float range = Mathf.Min(a.Range, e.range);
                    acc[idx] = new GateAccum(center, range, a.Rank);
                }
                // Rang inferieur : ignore.
            }
        }

        // Ramene une valeur dans [low, high] en preservant sa position relative dans
        // -1..1 (compression affine), pour garder la variance a l'interieur du gate.
        private static float CompressInto(float value, float low, float high)
        {
            if (high <= low) return Mathf.Clamp(low, -1f, 1f);
            // Position 0..1 de value dans -1..1, projetee dans [low, high].
            float t = Mathf.InverseLerp(-1f, 1f, value);
            return Mathf.Lerp(low, high, t);
        }

        // Seed deterministe par pion : combine l'id du pion. Stable pour un re-seed.
        private static int SeedFor(Pawn pawn)
        {
            if (pawn == null) return Rand.Int;
            return Gen.HashCombineInt(pawn.thingIDNumber, 0x7E5C1A);
        }

        // Etat d'accumulation d'un gate sur une facette.
        private struct GateAccum
        {
            public readonly float Center;
            public readonly float Range;
            public readonly int Rank;

            public GateAccum(float center, float range, int rank)
            {
                Center = center;
                Range = range;
                Rank = rank;
            }
        }
    }
}
