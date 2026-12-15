using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Psyche
{
    // Aucun tick : tout se calcule a la demande et se memoise, invalidation via DirtyCache().
    // Scribe : seulement les facettes brutes et les extremes annonces.
    public class CompPsyche : ThingComp, IPsycheFacetSource
    {
        public Pawn Pawn => parent as Pawn;

        // Indexees par storageIndex ; null tant que non seede.
        private float[] facets;

        private bool seeded;

        private readonly Dictionary<int, float> nodeCache = new Dictionary<int, float>();

        private readonly Dictionary<int, float> formulaCache = new Dictionary<int, float>();

        // Clef "facetIndex:+1" ou "facetIndex:-1".
        private HashSet<string> announcedExtremes = new HashSet<string>();

        // Remap par defName differe a PostLoadInit : seeder une facette manquante lit
        // story/genes, charges apres les comps.
        private List<float> loadedFacetValues;
        private List<string> loadedFacetDefs;

        public float GetFacet(PsycheFacetDef facet)
        {
            if (facet == null) return 0f;
            EnsureSeeded();
            int i = facet.storageIndex;
            if (facets == null || i < 0 || i >= facets.Length) return 0f;
            return facets[i];
        }

        // N'invalide pas le cache : l'appelant appelle DirtyCache apres sa serie.
        public bool SetFacetRaw(int index, float value)
        {
            EnsureSeeded();
            if (facets == null || index < 0 || index >= facets.Length) return false;
            value = Mathf.Clamp(value, -1f, 1f);
            if (facets[index] == value) return false;
            facets[index] = value;
            return true;
        }

        public float GetFacetRaw(int index)
        {
            EnsureSeeded();
            if (facets == null || index < 0 || index >= facets.Length) return 0f;
            return facets[index];
        }

        public float NodeValue(PsycheNodeDef node)
        {
            if (node == null) return 0f;
            EnsureSeeded();
            int key = node.storageIndex;
            if (nodeCache.TryGetValue(key, out float cached)) return cached;
            float v = node.ResolveRaw(this);
            nodeCache[key] = v;
            return v;
        }

        public float EvaluateFormula(int formulaId)
        {
            EnsureSeeded();
            if (formulaCache.TryGetValue(formulaId, out float cached)) return cached;
            float v = PsycheFormulas.Compute(formulaId, this);
            formulaCache[formulaId] = v;
            return v;
        }

        // Appele quand une facette bouge, jamais sur timer.
        public void DirtyCache()
        {
            nodeCache.Clear();
            formulaCache.Clear();
        }

        public bool Seeded => seeded;

        public void EnsureSeeded()
        {
            if (seeded && facets != null) return;
            if (facets == null) facets = new float[PsycheDatabase.FacetCount];
            PsycheSeeder.Seed(this, facets);
            seeded = true;
            DirtyCache();
        }

        public void ForceReseed()
        {
            facets = new float[PsycheDatabase.FacetCount];
            PsycheSeeder.Seed(this, facets);
            seeded = true;
            announcedExtremes.Clear();
            DirtyCache();
        }

        // Une seule annonce par entree en zone ; la sortie re-arme.
        public int ConsumeExtremeCrossing(int facetIndex, float value, float threshold)
        {
            int pole = 0;
            if (value >= threshold) pole = 1;
            else if (value <= -threshold) pole = -1;

            string posKey = facetIndex + ":1";
            string negKey = facetIndex + ":-1";

            if (pole == 0)
            {
                announcedExtremes.Remove(posKey);
                announcedExtremes.Remove(negKey);
                return 0;
            }

            string key = facetIndex + ":" + pole;
            string other = facetIndex + ":" + (-pole);
            announcedExtremes.Remove(other);
            if (announcedExtremes.Contains(key)) return 0;
            announcedExtremes.Add(key);
            return pole;
        }

        // Sans ces hooks, chaque pion croise restait dans le dictionnaire statique de
        // PsycheCache toute la session.
        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            PsycheCache.Forget(Pawn);
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            base.PostDestroy(mode, previousMap);
            PsycheCache.Forget(Pawn);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();

            // DefNames sauves en parallele : le storageIndex depend de l'ordre des Defs et
            // change avec le load order ou un addon.
            List<float> facetList = null;
            List<string> facetDefList = null;
            if (Scribe.mode == LoadSaveMode.Saving && facets != null)
            {
                facetList = new List<float>(facets);
                facetDefList = new List<string>(facets.Length);
                for (int i = 0; i < facets.Length; i++)
                {
                    facetDefList.Add(i < PsycheDatabase.Facets.Count ? PsycheDatabase.Facets[i].defName : string.Empty);
                }
            }
            Scribe_Collections.Look(ref facetList, "facets", LookMode.Value);
            Scribe_Collections.Look(ref facetDefList, "facetDefs", LookMode.Value);
            Scribe_Values.Look(ref seeded, "seeded", false);
            Scribe_Collections.Look(ref announcedExtremes, "announcedExtremes", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                loadedFacetValues = facetList;
                loadedFacetDefs = facetDefList;
                if (facetList == null || facetList.Count == 0)
                {
                    facets = null;
                    seeded = false;
                }
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (announcedExtremes == null) announcedExtremes = new HashSet<string>();
                RestoreFacetsFromLoad();
                DirtyCache();
            }
        }

        // Ordre change : remap par defName, et une facette absente de la save recoit un seed
        // frais. Saves sans facetDefs : copie positionnelle.
        private void RestoreFacetsFromLoad()
        {
            List<float> values = loadedFacetValues;
            List<string> defs = loadedFacetDefs;
            loadedFacetValues = null;
            loadedFacetDefs = null;

            if (values == null || values.Count == 0) return;

            int count = PsycheDatabase.FacetCount;
            bool sameOrder = defs != null && defs.Count == values.Count && defs.Count == count;
            if (sameOrder)
            {
                for (int i = 0; i < count; i++)
                {
                    if (defs[i] != PsycheDatabase.Facets[i].defName) { sameOrder = false; break; }
                }
            }

            if (sameOrder || defs == null || defs.Count != values.Count)
            {
                facets = new float[count];
                int n = Mathf.Min(values.Count, count);
                for (int i = 0; i < n; i++) facets[i] = Mathf.Clamp(values[i], -1f, 1f);
                return;
            }

            // Seed frais complet, puis valeurs sauvees la ou le defName existe encore.
            facets = new float[count];
            PsycheSeeder.Seed(this, facets);
            seeded = true;

            var indexByDefName = new Dictionary<string, int>(count);
            for (int i = 0; i < count; i++) indexByDefName[PsycheDatabase.Facets[i].defName] = i;

            var newIndexOfOldIndex = new int[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                if (indexByDefName.TryGetValue(defs[i], out int idx))
                {
                    facets[idx] = Mathf.Clamp(values[i], -1f, 1f);
                    newIndexOfOldIndex[i] = idx;
                }
                else
                {
                    newIndexOfOldIndex[i] = -1;
                }
            }

            // Les clefs d'hysteresis suivent le meme remap.
            if (announcedExtremes.Count > 0)
            {
                var remapped = new HashSet<string>();
                foreach (string key in announcedExtremes)
                {
                    int sep = key.IndexOf(':');
                    if (sep <= 0) continue;
                    if (!int.TryParse(key.Substring(0, sep), out int oldIdx)) continue;
                    if (oldIdx < 0 || oldIdx >= newIndexOfOldIndex.Length) continue;
                    int newIdx = newIndexOfOldIndex[oldIdx];
                    if (newIdx >= 0) remapped.Add(newIdx + key.Substring(sep));
                }
                announcedExtremes = remapped;
            }
        }
    }
}
