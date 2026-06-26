using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Genere un profil de personnalite COHERENT avec le pawn : une base aleatoire
    // (deux colons ne sont jamais identiques) nudgee par ses traits vanilla, pour
    // que la personnalite ne paraisse pas plaquee par-dessus le perso.
    //
    // Robustesse : tous les traits sont resolus par GetNamedSilentFail (zero crash
    // si un defName est absent : DLC manquant, variante de nom, mod). DefName et
    // degres verifies dans Core/Defs/TraitDefs (Traits_Singular / Traits_Spectrum).
    public static class PersonalitySeeder
    {
        // Amplitude de la base aleatoire. On laisse de la marge sous +-1 pour que les
        // EVENEMENTS de jeu (Module A) puissent ensuite pousser un axe a l'extreme.
        private const float BaseSigma = 0.30f;
        private const float BaseCap = 0.6f;

        public static PersonalityProfile Generate(Pawn p)
        {
            var prof = new PersonalityProfile
            {
                resilience = Base(),
                temperament = Base(),
                sociability = Base(),
                optimism = Base(),
                empathy = Base(),
                honesty = Base(),
                ambition = Base()
            };

            if (p?.story?.traits == null) return prof;
            TraitSet t = p.story.traits;

            // Optimisme : NaturalMood porte directement l'echelle (sanguine +2 .. depressive -2).
            prof.optimism = Clamp(prof.optimism + Degree(t, "NaturalMood") * 0.30f);

            // Resilience / Temperament : les nerfs (iron-willed/steadfast + .. nervous/volatile -).
            int nerves = Degree(t, "Nerves");
            int nervesSign = nerves > 0 ? 1 : (nerves < 0 ? -1 : 0);
            prof.resilience = Clamp(prof.resilience + nervesSign * 0.25f);
            prof.temperament = Clamp(prof.temperament - nervesSign * 0.20f);

            if (Has(t, "Tough")) prof.resilience = Clamp(prof.resilience + 0.25f);
            if (Has(t, "Bloodlust")) prof.temperament = Clamp(prof.temperament + 0.20f);

            if (Has(t, "Kind"))
            {
                prof.sociability = Clamp(prof.sociability + 0.25f);
                prof.temperament = Clamp(prof.temperament - 0.10f);
            }
            if (Has(t, "Abrasive"))
            {
                prof.sociability = Clamp(prof.sociability - 0.20f);
                prof.temperament = Clamp(prof.temperament + 0.10f);
            }
            // Psychopathe : affect plat -> moins gregaire.
            if (Has(t, "Psychopath")) prof.sociability = Clamp(prof.sociability - 0.15f);

            if (Has(t, "Wimp")) prof.resilience = Clamp(prof.resilience - 0.30f);
            // Non present dans le Core (mod) : silent fail, sans effet si absent.
            if (Has(t, "Recluse")) prof.sociability = Clamp(prof.sociability - 0.40f);

            // --- Dimensions psychologiques (Module C) ---
            // Empathie : Kind ++, Psychopathe/Bloodlust/Cannibale --.
            if (Has(t, "Kind")) prof.empathy = Clamp(prof.empathy + 0.45f);
            if (Has(t, "Psychopath")) { prof.empathy = Clamp(prof.empathy - 0.7f); prof.honesty = Clamp(prof.honesty - 0.3f); }
            if (Has(t, "Bloodlust")) prof.empathy = Clamp(prof.empathy - 0.4f);
            if (Has(t, "Cannibal")) prof.empathy = Clamp(prof.empathy - 0.3f);
            // Honnetete : Abrasive = franc/brut.
            if (Has(t, "Abrasive")) prof.honesty = Clamp(prof.honesty + 0.15f);
            // Ambition : Industriousness (Lazy - .. Industrious +) + Greedy.
            prof.ambition = Clamp(prof.ambition + Degree(t, "Industriousness") * 0.2f);
            if (Has(t, "Greedy")) prof.ambition = Clamp(prof.ambition + 0.3f);

            return prof;
        }

        private static TraitDef Def(string defName) =>
            DefDatabase<TraitDef>.GetNamedSilentFail(defName);

        private static bool Has(TraitSet t, string defName)
        {
            TraitDef def = Def(defName);
            return def != null && t.HasTrait(def);
        }

        private static int Degree(TraitSet t, string defName)
        {
            TraitDef def = Def(defName);
            return def != null ? t.DegreeOfTrait(def) : 0;
        }

        private static float Base() => Mathf.Clamp(Rand.Gaussian(0f, BaseSigma), -BaseCap, BaseCap);

        private static float Clamp(float v) => Mathf.Clamp(v, -1f, 1f);
    }
}
