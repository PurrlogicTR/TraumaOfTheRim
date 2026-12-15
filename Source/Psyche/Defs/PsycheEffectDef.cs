using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Psyche
{
    public enum PsycheEffectMode { Factor, Offset }

    // Factor multiplie la stat, Offset ajoute. Declarer le Def suffit : PsycheStatBridge
    // injecte le StatPart.
    public class PsycheEffectDef : Def
    {
        public StatDef statDef;
        public PsycheNodeDef node;
        public PsycheEffectMode mode = PsycheEffectMode.Factor;
        public SimpleCurve curve;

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
