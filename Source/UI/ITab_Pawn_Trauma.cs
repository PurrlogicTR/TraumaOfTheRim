using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Onglet "Psyche" de la fiche d'un colon : liste ses conditions mentales,
    // leur stade, le temps avant cristallisation, et les traitements qui aident/aggravent.
    // Injecte sur tous les humanlikes par TraumaTabInjector (compat HAR).
    public class ITab_Pawn_Trauma : ITab
    {
        private Vector2 scrollPos = Vector2.zero;

        public ITab_Pawn_Trauma()
        {
            size = new Vector2(520f, 480f);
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
                return p.health.hediffSet.hediffs.Any(h => h.def.HasModExtension<ConditionExtension>());
            }
        }

        protected override void FillTab()
        {
            Pawn pawn = SelPawn;
            if (pawn == null) return;

            Rect inner = new Rect(0f, 20f, size.x, size.y - 20f).ContractedBy(10f);

            // Bloc personnalite en tete, conditions dessous.
            float persH = PersonalityCardUtility.Draw(inner, pawn);
            if (persH > 0f)
            {
                Rect divider = new Rect(inner.x, inner.y + persH + 4f, inner.width, 1f);
                Widgets.DrawLineHorizontal(divider.x, divider.y, divider.width);
                persH += 10f;
            }

            Rect conditionsRect = new Rect(inner.x, inner.y + persH, inner.width, inner.height - persH);
            TraumaCardUtility.Draw(conditionsRect, pawn, ref scrollPos);
        }
    }
}
