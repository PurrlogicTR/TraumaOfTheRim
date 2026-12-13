using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Psyche
{
    // Carte de personnalite COMPACTE du Core (UI de base, generique sur la database) :
    //   - les 6 dimensions en barres bipolaires lisibles : libelle + barre (moyenne des
    //     3 facettes) + la facette dominante en mot de pole. Survol d'une ligne = le
    //     detail des 3 facettes en infobulle.
    //   - les traits marquants en pastilles colorees (les nodes dont la valeur depasse le
    //     seuil), qui s'enroulent sur plusieurs lignes.
    // Generique : aucun defName en dur. Libelles de pole depuis les Defs ; chrome Keyed.
    public static class PsycheCardUtility
    {
        private const float DimRowH = 30f;
        private const float DimLabelW = 116f;
        private const float DimWordW = 124f;
        private const float BarH = 12f;

        private const float NotableHeaderH = 24f;
        private const float ChipH = 22f;
        private const float ChipGap = 6f;
        private const float ChipPadX = 9f;

        private const float NeutralBand = 0.12f;
        private const float NotableThreshold = 0.45f;
        private const int MaxNotable = 8;

        private static readonly Color TrackBg = new Color(0.20f, 0.20f, 0.22f);
        private static readonly Color CenterTick = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color LowFill = new Color(0.38f, 0.60f, 0.86f);
        private static readonly Color HighFill = new Color(0.90f, 0.66f, 0.32f);
        private static readonly Color NeutralText = new Color(0.62f, 0.62f, 0.62f);
        private static readonly Color DimHeader = new Color(0.88f, 0.88f, 0.92f);
        private static readonly Color ChipBg = new Color(1f, 1f, 1f, 0.05f);

        // Dessine dimensions + traits marquants a partir de y. Renvoie le y final.
        public static float Draw(Rect rect, Pawn pawn, float y)
        {
            CompPsyche comp = PsycheCache.Get(pawn);
            if (comp == null) return y;

            y = DrawDimensions(rect, comp, y);
            y += 10f;
            y = DrawNotable(rect, comp, y);
            return y;
        }

        // --- 6 dimensions en barres ---
        private static float DrawDimensions(Rect rect, CompPsyche comp, float y)
        {
            Text.Font = GameFont.Small;
            List<PsycheDimensionDef> dims = PsycheDatabase.Dimensions;
            for (int d = 0; d < dims.Count; d++)
            {
                PsycheDimensionDef dim = dims[d];
                int[] indices = PsycheDatabase.DimensionFacetIndices[d];
                if (indices.Length == 0) continue;

                float mean = 0f;
                int dom = indices[0];
                for (int i = 0; i < indices.Length; i++)
                {
                    float fv = comp.GetFacetRaw(indices[i]);
                    mean += fv;
                    if (Mathf.Abs(fv) > Mathf.Abs(comp.GetFacetRaw(dom))) dom = indices[i];
                }
                mean /= indices.Length;

                Rect row = new Rect(rect.x, y, rect.width, DimRowH);
                Widgets.DrawHighlightIfMouseover(row);

                GUI.color = DimHeader;
                Widgets.Label(new Rect(row.x, y + (DimRowH - 22f) / 2f, DimLabelW, 22f), dim.LabelCap);
                GUI.color = Color.white;

                float barX = row.x + DimLabelW + 6f;
                float barW = row.width - DimLabelW - DimWordW - 18f;
                if (barW > 30f)
                    DrawBipolarBar(new Rect(barX, y + (DimRowH - BarH) / 2f, barW, BarH), mean);

                PsycheFacetDef domFacet = PsycheDatabase.Facets[dom];
                string word = PoleWord(domFacet.lowLabel, domFacet.highLabel, comp.GetFacetRaw(dom), out Color col);
                GUI.color = col;
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(new Rect(row.xMax - DimWordW, y, DimWordW, DimRowH), word);
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;

                // Infobulle construite seulement au survol, pas a chaque frame pour 6 lignes.
                if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, BuildDimTooltip(comp, dim, indices));
                y += DimRowH;
            }
            return y;
        }

        private static string BuildDimTooltip(CompPsyche comp, PsycheDimensionDef dim, int[] indices)
        {
            StringBuilder sb = new StringBuilder(dim.LabelCap);
            if (!dim.description.NullOrEmpty()) sb.Append("\n").Append(dim.description);
            sb.Append("\n");
            for (int i = 0; i < indices.Length; i++)
            {
                PsycheFacetDef f = PsycheDatabase.Facets[indices[i]];
                string w = PoleWord(f.lowLabel, f.highLabel, comp.GetFacetRaw(indices[i]), out _);
                sb.Append("\n  ").Append(f.LabelCap).Append(" : ").Append(w);
            }
            return sb.ToString();
        }

        // --- Traits marquants en pastilles ---
        private static float DrawNotable(Rect rect, CompPsyche comp, float y)
        {
            List<PsycheNodeDef> notable = GatherNotable(comp);
            if (notable.Count == 0) return y;

            Text.Font = GameFont.Small;
            GUI.color = DimHeader;
            Widgets.Label(new Rect(rect.x, y, rect.width, NotableHeaderH), "Psyche_UI_NotableTraits".Translate());
            GUI.color = Color.white;
            y += NotableHeaderH;

            Text.Font = GameFont.Tiny;
            float x = rect.x;
            for (int i = 0; i < notable.Count; i++)
            {
                PsycheNodeDef node = notable[i];
                float v = comp.NodeValue(node);
                string label = PoleLabel(node.lowLabel, node.highLabel, v, out Color col);
                float w = Text.CalcSize(label).x + ChipPadX * 2f;
                if (x + w > rect.xMax && x > rect.x) { x = rect.x; y += ChipH + ChipGap; }

                // Infobulle construite seulement au survol de la pastille.
                Rect chip = new Rect(x, y, w, ChipH);
                DrawChip(chip, label, col,
                    Mouse.IsOver(chip) ? node.LabelCap + " : " + v.ToString("0.00") : null);
                x += w + ChipGap;
            }
            y += ChipH;

            Text.Font = GameFont.Small;
            return y;
        }

        private static void DrawChip(Rect r, string text, Color col, string tip)
        {
            Widgets.DrawBoxSolid(r, ChipBg);
            GUI.color = col;
            Widgets.DrawBox(r);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(r, text);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        // --- Helpers ---
        private static void DrawBipolarBar(Rect r, float v)
        {
            Widgets.DrawBoxSolid(r, TrackBg);
            float cx = r.x + r.width / 2f;
            float half = r.width / 2f;
            float w = Mathf.Min(half, Mathf.Abs(v) * half);
            if (w > 0.5f)
            {
                Rect fill = v >= 0f ? new Rect(cx, r.y, w, r.height) : new Rect(cx - w, r.y, w, r.height);
                Widgets.DrawBoxSolid(fill, v >= 0f ? HighFill : LowFill);
            }
            Widgets.DrawBoxSolid(new Rect(cx - 0.5f, r.y, 1f, r.height), CenterTick);
        }

        // Mot de pole avec intensite (ex. "tres Compatissant"), pour les lignes.
        private static string PoleWord(string lowLabel, string highLabel, float v, out Color col)
        {
            string pole = PoleLabel(lowLabel, highLabel, v, out col);
            float a = Mathf.Abs(v);
            if (a < NeutralBand) return pole;
            string intensity = IntensityWord(a);
            return intensity.NullOrEmpty() ? pole : intensity + " " + pole;
        }

        // Libelle de pole nu (sans intensite), pour les pastilles compactes. Couleur out.
        private static string PoleLabel(string lowLabel, string highLabel, float v, out Color col)
        {
            float a = Mathf.Abs(v);
            if (a < NeutralBand)
            {
                col = NeutralText;
                return "Psyche_UI_Balanced".Translate();
            }
            string pole = v >= 0f ? highLabel : lowLabel;
            if (pole.NullOrEmpty()) pole = "?";
            Color poleCol = v >= 0f ? HighFill : LowFill;
            // Eclaircit vers le blanc avec l'intensite, pour la lisibilite sur fond sombre.
            col = Color.Lerp(NeutralText, Color.Lerp(poleCol, Color.white, 0.25f), Mathf.InverseLerp(NeutralBand, 1f, a));
            return pole;
        }

        private static string IntensityWord(float a)
        {
            if (a < 0.35f) return "Psyche_UI_Int_Slight".Translate();
            if (a < 0.55f) return "Psyche_UI_Int_Moderate".Translate();
            if (a < 0.80f) return "Psyche_UI_Int_Marked".Translate();
            return "Psyche_UI_Int_Extreme".Translate();
        }

        // Reutilises a chaque frame (UI mono-thread) : ni liste, ni closure, ni delegate
        // alloues par dessin. sortComp n'est renseigne que le temps du tri.
        private static readonly List<PsycheNodeDef> tmpNotable = new List<PsycheNodeDef>();
        private static CompPsyche sortComp;
        private static readonly System.Comparison<PsycheNodeDef> ByStrengthDesc =
            (x, z) => Mathf.Abs(sortComp.NodeValue(z)).CompareTo(Mathf.Abs(sortComp.NodeValue(x)));

        private static List<PsycheNodeDef> GatherNotable(CompPsyche comp)
        {
            List<PsycheNodeDef> list = tmpNotable;
            list.Clear();
            List<PsycheNodeDef> nodes = PsycheDatabase.Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (Mathf.Abs(comp.NodeValue(nodes[i])) >= NotableThreshold) list.Add(nodes[i]);
            }
            sortComp = comp;
            list.Sort(ByStrengthDesc);
            sortComp = null;
            if (list.Count > MaxNotable) list.RemoveRange(MaxNotable, list.Count - MaxNotable);
            return list;
        }
    }
}
