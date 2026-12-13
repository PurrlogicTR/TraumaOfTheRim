using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Onglet "Psyche" de la fiche d'un colon. Deux vues SEPAREES, choisies par un
    // selecteur en tete : "Personnalite" (carte compacte : dimensions + traits marquants)
    // et "Conditions" (les troubles mentaux, leur stade, cristallisation, traitements).
    // Chaque vue occupe toute la hauteur du corps. Injecte par TraumaTabInjector.
    public class ITab_Pawn_Trauma : ITab
    {
        private enum Mode { Personality, Conditions }

        private Mode mode = Mode.Conditions;
        private Vector2 scrollPos = Vector2.zero;

        private const float ToggleH = 28f;

        private static readonly Color SegActive = new Color(0.28f, 0.28f, 0.32f);
        private static readonly Color SegInactive = new Color(0.14f, 0.14f, 0.16f);
        private static readonly Color SegBorder = new Color(0.35f, 0.35f, 0.38f);
        private static readonly Color SegInactiveText = new Color(0.62f, 0.62f, 0.62f);

        public ITab_Pawn_Trauma()
        {
            size = new Vector2(540f, 560f);
            labelKey = "Trauma_TabPsyche";
            tutorTag = "TraumaPsyche";
        }

        // Visible sur tout colon humanlike (la personnalite concerne chaque colon), ou
        // sur tout humanlike portant une condition mentale.
        public override bool IsVisible
        {
            get
            {
                Pawn p = SelPawn;
                if (p?.health?.hediffSet == null) return false;
                if (p.RaceProps == null || !p.RaceProps.Humanlike) return false;
                if (p.IsColonist) return true;
                // Lu a chaque frame pour le pion selectionne : boucle sans allocation.
                List<Hediff> hediffs = p.health.hediffSet.hediffs;
                for (int i = 0; i < hediffs.Count; i++)
                    if (hediffs[i].def.HasModExtension<ConditionExtension>()) return true;
                return false;
            }
        }

        protected override void FillTab()
        {
            Pawn pawn = SelPawn;
            if (pawn == null) return;

            Rect inner = new Rect(0f, 20f, size.x, size.y - 20f).ContractedBy(10f);

            // Le selecteur n'apparait que si le pion a une personnalite a montrer ;
            // sinon (non-colon avec une condition) on affiche directement les conditions.
            bool subject = PersonalityModulation.IsSubject(pawn);
            float top = inner.y;
            if (subject)
            {
                DrawModeToggle(new Rect(inner.x, inner.y, inner.width, ToggleH));
                top = inner.y + ToggleH + 10f;
            }
            else
            {
                mode = Mode.Conditions;
            }

            Rect body = new Rect(inner.x, top, inner.width, inner.yMax - top);
            if (mode == Mode.Personality)
            {
                PersonalityCardUtility.Draw(body, pawn);
            }
            else
            {
                TraumaCardUtility.Draw(body, pawn, ref scrollPos);
            }
        }

        private void DrawModeToggle(Rect r)
        {
            float bw = r.width / 2f;
            if (DrawSegment(new Rect(r.x, r.y, bw, r.height), "Trauma_Tab_Conditions".Translate(), mode == Mode.Conditions))
                mode = Mode.Conditions;
            if (DrawSegment(new Rect(r.x + bw, r.y, bw, r.height), "Trauma_Tab_Personality".Translate(), mode == Mode.Personality))
                mode = Mode.Personality;
        }

        private static bool DrawSegment(Rect r, string label, bool active)
        {
            Widgets.DrawBoxSolid(r, active ? SegActive : SegInactive);
            GUI.color = SegBorder;
            Widgets.DrawBox(r);
            GUI.color = active ? Color.white : SegInactiveText;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(r, label);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            return Widgets.ButtonInvisible(r);
        }
    }
}
