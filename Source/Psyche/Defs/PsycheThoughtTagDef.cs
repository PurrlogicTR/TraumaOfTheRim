using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Psyche
{
    // Multiplicateur d'humeur par pion selon le node, lu par le postfix de MoodOffsetOfGroup.
    public class PsycheThoughtTagDef : Def
    {
        public ThoughtDef thought;
        public PsycheNodeDef node;
        public SimpleCurve curve;

        public float Multiplier(float nodeValue) => curve != null ? curve.Evaluate(nodeValue) : 1f;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
            if (thought == null) yield return "PsycheThoughtTagDef " + defName + " has no thought.";
            if (node == null) yield return "PsycheThoughtTagDef " + defName + " has no node.";
            if (curve == null) yield return "PsycheThoughtTagDef " + defName + " has no curve.";
        }
    }
}
