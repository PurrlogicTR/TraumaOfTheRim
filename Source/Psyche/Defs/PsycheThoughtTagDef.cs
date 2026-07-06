using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Psyche
{
    // Tag un ThoughtDef avec un node + une courbe : le multiplicateur d'humeur de cette
    // pensee, PAR PION, selon la valeur du node. Ex. un compatissant encaisse une mort
    // plus fort (mult > 1 sur une humeur negative), un brise vit le rejet plus durement.
    // Lu par le Postfix sur ThoughtHandler.MoodOffsetOfGroup.
    public class PsycheThoughtTagDef : Def
    {
        public ThoughtDef thought;
        public PsycheNodeDef node;
        public SimpleCurve curve;

        // Multiplicateur d'humeur pour une valeur de node. 1 = neutre.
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
