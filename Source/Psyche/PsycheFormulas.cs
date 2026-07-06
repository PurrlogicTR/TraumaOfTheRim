using System;
using System.Collections.Generic;

namespace Psyche
{
    // Registre de formules d'effet custom. Un mod enregistre une fonction
    // CompPsyche -> float et recoit un id int. Le resultat est cache par comp
    // (formulaCache), invalide en meme temps que les nodes via DirtyCache().
    //
    //   int id = PsycheFormulas.Register("myMod.workZeal", c => c.NodeValue(zeal) * 0.2f);
    //   float v = pawn.Evaluate(id);
    //
    // Les ids sont denses et stables dans une session. Re-register d'une meme clef
    // renvoie l'id existant (idempotent).
    public static class PsycheFormulas
    {
        private static readonly List<Func<CompPsyche, float>> Funcs = new List<Func<CompPsyche, float>>();
        private static readonly Dictionary<string, int> IdByKey = new Dictionary<string, int>();

        // Enregistre une formule. Renvoie son id (reutilise si la clef existe deja).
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

        // Calcul brut (sans cache) d'une formule sur un comp. Le cache vit dans le comp.
        public static float Compute(int formulaId, CompPsyche comp)
        {
            if (formulaId < 0 || formulaId >= Funcs.Count) return 0f;
            return Funcs[formulaId](comp);
        }
    }
}
