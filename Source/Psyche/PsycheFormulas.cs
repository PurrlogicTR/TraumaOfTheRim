using System;
using System.Collections.Generic;

namespace Psyche
{
    // Ids denses et stables dans une session ; re-register d'une clef renvoie l'id existant.
    // Resultat cache par comp, invalide avec les nodes via DirtyCache().
    public static class PsycheFormulas
    {
        private static readonly List<Func<CompPsyche, float>> Funcs = new List<Func<CompPsyche, float>>();
        private static readonly Dictionary<string, int> IdByKey = new Dictionary<string, int>();

        public static int Register(string key, Func<CompPsyche, float> fn)
        {
            if (key == null) throw new ArgumentNullException("key");
            if (fn == null) throw new ArgumentNullException("fn");
            if (IdByKey.TryGetValue(key, out int existing))
            {
                Funcs[existing] = fn;
                return existing;
            }
            int id = Funcs.Count;
            Funcs.Add(fn);
            IdByKey[key] = id;
            return id;
        }

        public static bool TryGetId(string key, out int id) => IdByKey.TryGetValue(key, out id);

        public static int Count => Funcs.Count;

        // Sans cache : le cache vit dans le comp.
        public static float Compute(int formulaId, CompPsyche comp)
        {
            if (formulaId < 0 || formulaId >= Funcs.Count) return 0f;
            return Funcs[formulaId](comp);
        }
    }
}
