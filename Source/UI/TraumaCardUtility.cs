using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Rendu de l'onglet Psyche : une carte par condition mentale (hediff a ConditionExtension).
    // Carte = encart icone a gauche, titre + description, barre de stade, lignes traitement +/-,
    // et un bouton info qui ouvre le detail complet.
    public static class TraumaCardUtility
    {
        private const float CardHeight = 150f;
        private const float IconSize = 56f;
        private const float Pad = 10f;

        private static readonly Color CardBg = new Color(1f, 1f, 1f, 0.05f);
        private static readonly Color BarBg = new Color(0.18f, 0.18f, 0.18f);
        private static readonly Color BarLow = new Color(0.45f, 0.55f, 0.35f);
        private static readonly Color BarMid = new Color(0.78f, 0.62f, 0.30f);
        private static readonly Color BarHigh = new Color(0.72f, 0.32f, 0.27f);
        private static readonly Color Helps = new Color(0.55f, 0.82f, 0.45f);

        // Reutilisee a chaque frame (UI mono-thread) : pas de liste allouee par dessin.
        private static readonly List<Hediff> tmpConditions = new List<Hediff>();

        public static void Draw(Rect rect, Pawn pawn, ref Vector2 scrollPos)
        {
            List<Hediff> conditions = tmpConditions;
            conditions.Clear();
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
                if (hediffs[i].def.HasModExtension<ConditionExtension>()) conditions.Add(hediffs[i]);

            if (conditions.Count == 0)
            {
                Widgets.Label(rect, "Trauma_UI_StableNoConditions".Translate());
                return;
            }

            float viewHeight = conditions.Count * (CardHeight + 8f);
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, viewHeight);
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);

            float y = 0f;
            foreach (Hediff h in conditions)
            {
                DrawCard(new Rect(0f, y, viewRect.width, CardHeight), h);
                y += CardHeight + 8f;
            }

            Widgets.EndScrollView();
        }

        private static void DrawCard(Rect card, Hediff hediff)
        {
            ConditionExtension ext = hediff.def.GetModExtension<ConditionExtension>();
            Widgets.DrawBoxSolid(card, CardBg);
            Rect inner = card.ContractedBy(Pad);

            // Encart icone
            Rect iconRect = new Rect(inner.x, inner.y, IconSize, IconSize);
            DrawIcon(iconRect, hediff, ext);

            // Bouton info
            Rect infoRect = new Rect(inner.xMax - 24f, inner.y, 24f, 24f);
            if (Widgets.ButtonText(infoRect, "?"))
            {
                Find.WindowStack.Add(new Dialog_MessageBox(BuildDetail(hediff, ext)));
            }
            TooltipHandler.TipRegion(infoRect, "Trauma_UI_MoreInfo".Translate());

            float tx = iconRect.xMax + 10f;
            float tw = infoRect.x - tx - 6f;

            // Titre
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(tx, inner.y, tw, 26f),
                hediff.LabelCap.Colorize(ColoredText.TipSectionTitleColor));

            // Description courte
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.78f, 0.78f, 0.78f);
            Widgets.Label(new Rect(tx, inner.y + 24f, tw, 34f), hediff.def.description);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            // Barre de stade + libelle
            Rect barRect = new Rect(inner.x, inner.y + 64f, inner.width, 18f);
            DrawSeverityBar(barRect, hediff);

            HediffComp_Trauma comp = hediff.TryGetComp<HediffComp_Trauma>();
            string stage = hediff.CurStage != null ? hediff.CurStage.label.CapitalizeFirst() : null;
            string state = comp?.IsInnate == true
                ? "Trauma_UI_InnateCondition".Translate()
                : "Trauma_UI_Recovering".Translate();
            if (comp?.IsInnate != true && comp?.IsStabilized == true)
                state = "Trauma_UI_Stabilized".Translate();
            else if (comp?.Supporter != null)
                state = "Trauma_UI_SupportedBy".Translate(comp.Supporter.LabelShortCap);

            string sevLine = stage.NullOrEmpty() ? state : stage + "  -  " + state;
            if (comp?.IsRecurrence == true && hediff.CurStageIndex >= 2)
                sevLine += "  -  " + "Trauma_UI_ScarRisk".Translate(comp.DaysUntilCrystallize.ToString("0.0"));

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(barRect, sevLine);
            Text.Anchor = TextAnchor.UpperLeft;

            // Traitements
            float ty = inner.y + 88f;
            if (comp != null && !comp.CauseLabel.NullOrEmpty())
            {
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(inner.x, ty, inner.width, 18f),
                    "Trauma_UI_Cause".Translate(comp.CauseLabel));
                ty += 18f;
            }
            if (ext != null)
            {
                DrawChemLine(inner.x, ty, inner.width, "Trauma_UI_HelpedBy".Translate(), ext.helpedByChemicals, Helps);
            }
            Text.Font = GameFont.Small;
        }

        private static void DrawIcon(Rect rect, Hediff hediff, ConditionExtension ext)
        {
            Texture2D tex = null;
            if (ext != null && !ext.iconPath.NullOrEmpty())
                tex = ContentFinder<Texture2D>.Get(ext.iconPath, false);

            Color frame = StageColor(hediff);
            Widgets.DrawBoxSolid(rect, new Color(0.12f, 0.12f, 0.12f));
            if (tex != null)
            {
                GUI.DrawTexture(rect.ContractedBy(3f), tex, ScaleMode.ScaleToFit);
            }
            else
            {
                // Placeholder en attendant le vrai logo: pastille coloree par severite.
                Widgets.DrawBoxSolid(rect.ContractedBy(12f), frame);
            }
            GUI.color = frame;
            Widgets.DrawBox(rect);
            GUI.color = Color.white;
        }

        private static void DrawSeverityBar(Rect rect, Hediff hediff)
        {
            float pct = Mathf.Clamp01(hediff.Severity / Mathf.Max(0.01f, hediff.def.maxSeverity));
            Widgets.DrawBoxSolid(rect, BarBg);
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * pct, rect.height), StageColor(hediff));
            Widgets.DrawBox(rect);
        }

        private static Color StageColor(Hediff hediff) =>
            hediff.CurStageIndex >= 2 ? BarHigh : (hediff.CurStageIndex == 1 ? BarMid : BarLow);

        // Noms des produits par liste de condition : les Defs ne changent pas en partie, la
        // jointure est faite une fois au lieu d'un LINQ + Join par carte a chaque frame.
        private static readonly Dictionary<List<ChemicalDef>, string> chemNamesByList =
            new Dictionary<List<ChemicalDef>, string>();

        private static float DrawChemLine(float x, float y, float width, string prefix, List<ChemicalDef> chems, Color color)
        {
            if (chems == null || chems.Count == 0) return y;
            if (!chemNamesByList.TryGetValue(chems, out string names))
            {
                names = string.Join(", ", chems.Where(c => c != null).Select(c => c.label).ToArray());
                chemNamesByList[chems] = names;
            }
            if (names.NullOrEmpty()) return y;

            Color old = GUI.color;
            GUI.color = color;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(x, y, width, 18f), prefix + ": " + names);
            GUI.color = old;
            return y + 18f;
        }

        private static string BuildDetail(Hediff hediff, ConditionExtension ext)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(hediff.def.description);
            sb.AppendLine();

            string stage = hediff.CurStage != null ? hediff.CurStage.label : null;
            sb.AppendLine("Trauma_UI_DetailSeverity".Translate() + hediff.Severity.ToStringPercent() + (!stage.NullOrEmpty() ? " (" + stage + ")" : ""));

            HediffComp_Trauma comp = hediff.TryGetComp<HediffComp_Trauma>();
            if (comp?.IsRecurrence == true)
                sb.AppendLine("Trauma_UI_DetailScarRisk".Translate(comp.DaysUntilCrystallize.ToString("0.0")));

            if (ext != null)
            {
                if (ext.helpedByChemicals != null && ext.helpedByChemicals.Any(c => c != null))
                    sb.AppendLine("\n" + "Trauma_UI_HelpedBy".Translate() + ": " + string.Join(", ", ext.helpedByChemicals.Where(c => c != null).Select(c => c.label).ToArray()));
            }

            return sb.ToString();
        }
    }
}
