using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Psyche
{
    // StatPart generique injecte sur chaque StatDef cible d'au moins un PsycheEffectDef
    // (cf. PsycheStatBridge). Une instance par StatDef ; elle porte la liste des effets
    // qui la concernent. Lecture seule des nodes (cache du comp), no-tick. Inerte si
    // PsycheRuntime.Enabled est false ou si le pion n'a pas de psyche.
    public class StatPart_Psyche : StatPart
    {
        // Injectee par PsycheStatBridge a la construction. Les effets ciblant parentStat.
        public List<PsycheEffectDef> effects;

        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!PsycheRuntime.Enabled || effects == null) return;
            if (!(req.Thing is Pawn p)) return;
            CompPsyche comp = PsycheCache.Get(p);
            if (comp == null) return;

            for (int i = 0; i < effects.Count; i++)
            {
                PsycheEffectDef e = effects[i];
                if (e.node == null) continue;
                float r = e.Evaluate(comp.NodeValue(e.node));
                if (e.mode == PsycheEffectMode.Factor) val *= r;
                else val += r;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!PsycheRuntime.Enabled || effects == null) return null;
            if (!(req.Thing is Pawn p)) return null;
            CompPsyche comp = PsycheCache.Get(p);
            if (comp == null) return null;

            StringBuilder sb = null;
            for (int i = 0; i < effects.Count; i++)
            {
                PsycheEffectDef e = effects[i];
                if (e.node == null) continue;
                float r = e.Evaluate(comp.NodeValue(e.node));
                bool neutral = e.mode == PsycheEffectMode.Factor
                    ? Mathf.Approximately(r, 1f)
                    : Mathf.Approximately(r, 0f);
                if (neutral) continue;

                string val = e.mode == PsycheEffectMode.Factor
                    ? "x" + r.ToString("0.00")
                    : (r >= 0 ? "+" : "") + r.ToString("0.###");
                if (sb == null) sb = new StringBuilder("Trauma_Psy_Tags".Translate().Resolve());
                sb.Append("\n  ").Append(e.node.LabelCap).Append(": ").Append(val);
            }
            return sb?.ToString();
        }
    }
}
