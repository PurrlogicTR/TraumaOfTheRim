using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Psyche
{
    // Index dense construit au demarrage. Generique : une facette, un node ou une gate
    // ajoute en XML est pris en compte sans C#.
    [StaticConstructorOnStartup]
    public static class PsycheDatabase
    {
        public static List<PsycheFacetDef> Facets = new List<PsycheFacetDef>();
        public static List<PsycheDimensionDef> Dimensions = new List<PsycheDimensionDef>();
        public static List<PsycheNodeDef> Nodes = new List<PsycheNodeDef>();

        public static int FacetCount;
        public static int NodeCount;

        public static List<int[]> DimensionFacetIndices = new List<int[]>();
        public static int[] FacetDimensionOfIndex;

        // Clef trait : (shortHash << 16) | (degree + 256). Clef gene : shortHash brut.
        public static Dictionary<int, List<GateEntry>> TraitGates = new Dictionary<int, List<GateEntry>>();
        public static Dictionary<int, List<GateEntry>> GeneGates = new Dictionary<int, List<GateEntry>>();

        static PsycheDatabase()
        {
            Build();
        }

        public static void Build()
        {
            Facets = new List<PsycheFacetDef>(DefDatabase<PsycheFacetDef>.AllDefsListForReading);
            Dimensions = new List<PsycheDimensionDef>(DefDatabase<PsycheDimensionDef>.AllDefsListForReading);
            Nodes = new List<PsycheNodeDef>(DefDatabase<PsycheNodeDef>.AllDefsListForReading);

            for (int i = 0; i < Facets.Count; i++)
            {
                Facets[i].storageIndex = i;
            }
            FacetCount = Facets.Count;

            for (int i = 0; i < Nodes.Count; i++)
            {
                Nodes[i].storageIndex = i;
            }
            NodeCount = Nodes.Count;

            BuildDimensions();
            BuildGates();
            ValidateNodeWeights();
        }

        private static void BuildDimensions()
        {
            DimensionFacetIndices = new List<int[]>();
            FacetDimensionOfIndex = new int[FacetCount];
            for (int i = 0; i < FacetCount; i++) FacetDimensionOfIndex[i] = -1;

            for (int d = 0; d < Dimensions.Count; d++)
            {
                PsycheDimensionDef dim = Dimensions[d];

                // Les deux sens de declaration : <facets> de la dimension et <dimension> de la facette.
                List<int> indices = new List<int>();
                HashSet<int> seen = new HashSet<int>();

                if (dim.facets != null)
                {
                    foreach (PsycheFacetDef f in dim.facets)
                    {
                        if (f != null && seen.Add(f.storageIndex))
                        {
                            indices.Add(f.storageIndex);
                        }
                    }
                }
                foreach (PsycheFacetDef f in Facets)
                {
                    if (f.dimension == dim && seen.Add(f.storageIndex))
                    {
                        indices.Add(f.storageIndex);
                    }
                }

                int[] arr = indices.ToArray();
                DimensionFacetIndices.Add(arr);
                foreach (int idx in arr)
                {
                    FacetDimensionOfIndex[idx] = d;
                }
            }
        }

        private static void BuildGates()
        {
            TraitGates = new Dictionary<int, List<GateEntry>>();
            GeneGates = new Dictionary<int, List<GateEntry>>();

            foreach (PsycheGateDef gate in DefDatabase<PsycheGateDef>.AllDefsListForReading)
            {
                if (gate.facets == null || gate.facets.Count == 0) continue;

                if (gate.IsGene)
                {
                    GeneDef geneDef = DefDatabase<GeneDef>.GetNamedSilentFail(gate.gene);
                    if (geneDef == null) continue;
                    Merge(GeneGates, geneDef.shortHash, gate.facets);
                }
                else
                {
                    TraitDef traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(gate.trait);
                    if (traitDef == null) continue;
                    int key = TraitKey(traitDef.shortHash, gate.degree);
                    Merge(TraitGates, key, gate.facets);
                }
            }
        }

        private static void Merge(Dictionary<int, List<GateEntry>> map, int key, List<GateEntry> entries)
        {
            if (!map.TryGetValue(key, out List<GateEntry> list))
            {
                list = new List<GateEntry>();
                map[key] = list;
            }
            list.AddRange(entries);
        }

        // Degre vanilla -256..256, meme schema que Rimpsyche.
        public static int TraitKey(ushort shortHash, int degree)
        {
            return (shortHash << 16) | (degree + 256);
        }

        // Tuning, pas correctness : le clamp final protege de toute facon.
        private static void ValidateNodeWeights()
        {
            foreach (PsycheNodeDef node in Nodes)
            {
                if (node.weights == null || node.weights.Count == 0) continue;
                float sum = 0f;
                foreach (FacetWeight w in node.weights)
                {
                    if (w.facet == null)
                    {
                        Log.Warning("[Psyche] Node " + node.defName + " has a null facet in its weights.");
                        continue;
                    }
                    sum += Mathf.Abs(w.weight);
                }
                if (Mathf.Abs(sum - 1f) > 0.01f)
                {
                    Log.Warning("[Psyche] Node " + node.defName + " absolute weight sum is " +
                                sum.ToString("0.###") + " (expected 1). Tuning only, not fatal.");
                }
            }
        }
    }
}
