using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Psyche
{
    public enum PsycheEffectMode { Factor, Offset }

    // Un effet data-driven : un node module un StatDef. mode Factor -> multiplie la stat,
    // Offset -> ajoute. La courbe mappe la valeur du node (-1..+1) vers le facteur (1 =
    // neutre) ou l'offset (0 = neutre). Declarer un PsycheEffectDef en XML suffit : le
    // StatPart generique est injecte automatiquement sur le StatDef cible
    // (PsycheStatBridge). Zero C# par stat - c'est le levier "economique" du plan.
    public class PsycheEffectDef : Def
    {
        public StatDef statDef;
        public PsycheNodeDef node;
        public PsycheEffectMode mode = PsycheEffectMode.Factor;
        public SimpleCurve curve;

        // Facteur ou offset pour une valeur de node donnee. Neutre si pas de courbe.
        public float Evaluate(float nodeValue)
        {
            if (curve != null) return curve.Evaluate(nodeValue);
            return mode == PsycheEffectMode.Factor ? 1f : 0f;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
            if (statDef == null) yield return "PsycheEffectDef " + defName + " has no statDef.";
            if (node == null) yield return "PsycheEffectDef " + defName + " has no node.";
            if (curve == null) yield return "PsycheEffectDef " + defName + " has no curve.";
        }
    }
}
