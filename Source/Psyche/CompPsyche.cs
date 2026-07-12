using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Psyche
{
    // Le stockage. Un ThingComp porte par chaque pion eligible (humanlike + charnel).
    //
    // Il porte les N floats de facettes (-1..+1), un petit etat d'annonces d'extremes
    // (hysteresis : on ne notifie un franchissement de pole qu'une fois), et les caches
    // de derivation. AUCUN tick : ni CompTick ni CompTickInterval. Tout se calcule a la
    // demande et se memoise ; l'invalidation est explicite via DirtyCache().
    //
    // Scribe UNIQUEMENT : les valeurs brutes de facettes + le set des extremes annonces.
    // Nodes, gates et formules sont recalcules au load (seed paresseux + caches vides).
    public class CompPsyche : ThingComp, IPsycheFacetSource
    {
        public Pawn Pawn => parent as Pawn;

        // Les valeurs brutes des facettes, indexees par PsycheFacetDef.storageIndex.
        // Allouees a la taille de la database. null tant que non seede (seed paresseux).
        private float[] facets;

        // Vrai une fois le seeding effectue. Persiste : un comp charge avec des facets
        // non nulles est deja seede.
        private bool seeded;

        // Cache des nodes resolus, clef = PsycheNodeDef.storageIndex. Vide au load.
        private readonly Dictionary<int, float> nodeCache = new Dictionary<int, float>();

        // Cache des formules custom, clef = formulaId (PsycheFormulas). Vide au load.
        private readonly Dictionary<int, float> formulaCache = new Dictionary<int, float>();

        // Set des poles extremes deja annonces, pour l'hysteresis des evenements.
        // Clef = "facetIndex:+1" ou "facetIndex:-1". Sauvegarde.
        private HashSet<string> announcedExtremes = new HashSet<string>();

        // Donnees brutes du Scribe entre LoadingVars et PostLoadInit. Le remap par
        // defName ne peut pas se faire a LoadingVars : le seeding d'une facette
        // manquante lit story/genes, qui ne sont charges qu'apres les comps.
        private List<float> loadedFacetValues;
        private List<string> loadedFacetDefs;

        // --- Acces facettes -------------------------------------------------

        // Implemente IPsycheFacetSource. Declenche le seed paresseux au premier acces.
        public float GetFacet(PsycheFacetDef facet)
        {
            if (facet == null) return 0f;
            EnsureSeeded();
            int i = facet.storageIndex;
            if (facets == null || i < 0 || i >= facets.Length) return 0f;
            return facets[i];
        }

        // Affecte directement la valeur brute (clampee) d'une facette par son index.
        // N'invalide pas le cache (l'appelant le fait apres une serie de changements).
        // Retourne vrai si la valeur stockee a change.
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

        // --- Caches ---------------------------------------------------------

        // Valeur memoisee d'un node (-1..1). Resolution generique via la database.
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

        // Resultat memoise d'une formule custom enregistree (PsycheFormulas).
        public float EvaluateFormula(int formulaId)
        {
            EnsureSeeded();
            if (formulaCache.TryGetValue(formulaId, out float cached)) return cached;
            float v = PsycheFormulas.Compute(formulaId, this);
            formulaCache[formulaId] = v;
            return v;
        }

        // Invalide tous les caches derives. Appele quand une facette bouge (seeding,
        // mutation, changement de trait). JAMAIS sur timer.
        public void DirtyCache()
        {
            nodeCache.Clear();
            formulaCache.Clear();
        }

        // --- Seeding paresseux ---------------------------------------------

        public bool Seeded => seeded;

        // Genere la personnalite au premier acces si necessaire. Idempotent.
        public void EnsureSeeded()
        {
            if (seeded && facets != null) return;
            if (facets == null) facets = new float[PsycheDatabase.FacetCount];
            PsycheSeeder.Seed(this, facets);
            seeded = true;
            DirtyCache();
        }

        // Reseed force (ex. clean re-seed a l'install d'une nouvelle version).
        public void ForceReseed()
        {
            facets = new float[PsycheDatabase.FacetCount];
            PsycheSeeder.Seed(this, facets);
            seeded = true;
            announcedExtremes.Clear();
            DirtyCache();
        }

        // --- Hysteresis des extremes ---------------------------------------

        // Renvoie le pole franchi (+1 / -1) si la facette vient d'entrer en zone
        // extreme et que ce franchissement n'a pas encore ete annonce ; 0 sinon.
        // Marque l'annonce. Sort de zone -> reset de l'annonce (re-armable).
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

        // --- Eviction du lookup statique -------------------------------------

        // Sans ces hooks, PsycheCache.Forget n'etait jamais appele et chaque pion
        // croise (raider, visiteur, prisonnier) restait route dans le dictionnaire
        // statique pour toute la session (finding review, audit). Idempotent : un
        // Get() ulterieur sur un pion encore vivant re-memoise via GetComp.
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

        // --- Save -----------------------------------------------------------

        public override void PostExposeData()
        {
            base.PostExposeData();

            // On serialise le tableau de facettes en liste pour la robustesse du Scribe,
            // AVEC les defNames en parallele : le storageIndex est positionnel (ordre
            // d'enregistrement des Defs), donc instable entre deux sessions (addon qui
            // ajoute une facette, changement de load order, facette inseree au milieu
            // du XML par une mise a jour). Sans identite persistee, un decalage d'ordre
            // reattribuerait silencieusement chaque valeur a la mauvaise facette
            // (finding review, audit).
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
                // Le remap attend PostLoadInit : seeder une facette manquante lit
                // story/genes, pas encore charges ici.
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
                // Caches non sauvegardes : ils repartent vides, recalcul a la demande.
                DirtyCache();
            }
        }

        // Reconstruit le tableau de facettes depuis les donnees chargees, par defName.
        // Ordre identique -> copie directe. Ordre different -> remap par defName, et
        // toute facette ABSENTE de la save (ajoutee depuis) recoit son seed frais au
        // lieu de rester epinglee a 0 (finding review, audit). Les saves d'avant ce
        // format (pas de facetDefs) retombent sur la copie positionnelle historique.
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
                // Fast path (ordre inchange) ou save legacy sans defNames : positionnel.
                facets = new float[count];
                int n = Mathf.Min(values.Count, count);
                for (int i = 0; i < n; i++) facets[i] = Mathf.Clamp(values[i], -1f, 1f);
                return;
            }

            // L'ordre a change : seed frais complet (deterministe par pion, story et
            // genes sont charges a PostLoadInit), puis on ecrase avec les valeurs
            // sauvees la ou le defName existe encore.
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
                    newIndexOfOldIndex[i] = -1; // facette disparue : valeur abandonnee
                }
            }

            // Les clefs d'hysteresis ("index:pole") suivent le meme remap, sinon elles
            // pointeraient sur les mauvaises facettes.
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
