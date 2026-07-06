using Psyche;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Vue "Personnalite" de l'onglet Psyche : la carte compacte du Core (dimensions en
    // barres + traits marquants en pastilles) plus les extras Trauma (compteur chirurgien,
    // affinite/clash). Dessinee sur toute la hauteur du corps de l'onglet, sans scroll
    // (le contenu compact tient). La gate IsSubject masque la vue pour les non-sujets.
    public static class PersonalityCardUtility
    {
        private const float RowH = 22f;

        private static readonly Color DimLabel = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color Affinity = new Color(0.55f, 0.82f, 0.45f);
        private static readonly Color Clash = new Color(0.86f, 0.42f, 0.36f);

        // Renvoie la hauteur occupee (0 si non-sujet).
        public static float Draw(Rect rect, Pawn pawn)
        {
            if (!PersonalityModulation.IsSubject(pawn)) return 0f;

            float y = rect.y;

            if (!pawn.HasPsyche())
            {
                GUI.color = DimLabel;
                Widgets.Label(new Rect(rect.x, y, rect.width, RowH), "Trauma_Pers_Pending".Translate());
                GUI.color = Color.white;
                return RowH;
            }

            y = PsycheCardUtility.Draw(rect, pawn, y);

            int ops = GameComponent_TraumaWatcher.Get()?.GetSurgeonOps(pawn) ?? 0;
            GatherCompat(pawn, out Pawn bestFriend, out float best, out Pawn worstClash, out float worst);
            bool hasAff = bestFriend != null && best >= PersonalityCompat.MildThreshold;
            bool hasClash = worstClash != null && worst <= -PersonalityCompat.MildThreshold;

            if (ops > 0 || hasAff || hasClash)
            {
                y += 8f;
                Text.Font = GameFont.Tiny;
                if (ops > 0)
                {
                    int deg = MadScience.DegreeForOps(ops);
                    string line = "Trauma_MadScience_OpsLine".Translate(ops);
                    if (deg > 0) line += " · " + ("Trauma_MadScience_Tier" + deg).Translate();
                    Widgets.Label(new Rect(rect.x, y, rect.width, RowH), line);
                    y += RowH;
                }
                if (hasAff)
                {
                    GUI.color = Affinity;
                    Widgets.Label(new Rect(rect.x, y, rect.width, RowH), "Trauma_Psy_Affinity".Translate(bestFriend.LabelShortCap));
                    y += RowH;
                }
                if (hasClash)
                {
                    GUI.color = Clash;
                    Widgets.Label(new Rect(rect.x, y, rect.width, RowH), "Trauma_Psy_Clash".Translate(worstClash.LabelShortCap));
                    y += RowH;
                }
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }

            return y - rect.y;
        }

        private static void GatherCompat(Pawn pawn, out Pawn bestFriend, out float best, out Pawn worstClash, out float worst)
        {
            bestFriend = null; worstClash = null; best = 0f; worst = 0f;
            if (pawn.Map?.mapPawns == null) return;
            foreach (Pawn other in pawn.Map.mapPawns.FreeColonistsSpawned)
            {
                if (other == pawn || !PersonalityModulation.IsSubject(other)) continue;
                float s = PersonalityCompat.Score(pawn, other);
                if (s > best) { best = s; bestFriend = other; }
                if (s < worst) { worst = s; worstClash = other; }
            }
        }
    }
}
