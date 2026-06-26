using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Bloc Personnalite de l'onglet Psyche : un radar des 7 traits (4 axes + 3 dimensions),
    // les tags psychologiques marques, et un recap de compatibilite (affinite / clash).
    public static class PersonalityCardUtility
    {
        private const float HeaderH = 24f;
        private const float TagRowH = 22f;
        private const float RadarSize = 148f;

        private static readonly Color DimLabel = new Color(0.55f, 0.55f, 0.55f);

        private static readonly PsychDimension[] DimList =
        {
            PsychDimension.Empathy,
            PsychDimension.Honesty,
            PsychDimension.Ambition
        };

        // Dessine le bloc et renvoie la hauteur consommee (pour empiler les conditions dessous).
        public static float Draw(Rect rect, Pawn pawn)
        {
            // Pas de bloc pour les non-sujets (desactive, non-humanlike, enfant Biotech).
            if (!PersonalityModulation.IsSubject(pawn)) return 0f;

            float y = rect.y;

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(rect.x, y, rect.width, HeaderH),
                "Trauma_Pers_Header".Translate().Colorize(ColoredText.TipSectionTitleColor));
            y += HeaderH + 2f;

            // Lecture SEULE : le seed se fait dans le tick (synchronise, sur en MP).
            PersonalityProfile prof = GameComponent_TraumaWatcher.Get()?.GetProfile(pawn);
            if (prof == null)
            {
                GUI.color = DimLabel;
                Widgets.Label(new Rect(rect.x, y, rect.width, TagRowH), "Trauma_Pers_Pending".Translate());
                GUI.color = Color.white;
                return (y + TagRowH) - rect.y;
            }

            y += PersonalityRadarUtility.Draw(rect, prof, y, RadarSize);
            y += 4f;
            y = DrawDimensionsAndCompat(rect, pawn, prof, y);
            return y - rect.y;
        }

        // Tags des dimensions psychologiques marquees + meilleure affinite / pire clash sur la map.
        private static float DrawDimensionsAndCompat(Rect rect, Pawn pawn, PersonalityProfile prof, float y)
        {
            Text.Font = GameFont.Tiny;

            List<string> tags = new List<string>();
            foreach (PsychDimension dim in DimList)
            {
                int tag = prof.DimTag(dim);
                if (tag != 0) tags.Add(PsychText.TagLabel(dim, tag));
            }
            if (tags.Count > 0)
            {
                Widgets.Label(new Rect(rect.x, y, rect.width, TagRowH),
                    "Trauma_Psy_Tags".Translate() + " " + string.Join(", ", tags.ToArray()));
                y += TagRowH;
            }

            // Module D : ligne chirurgien (operations realisees + palier mad scientist).
            if (prof.opsDone > 0)
            {
                int deg = MadScience.DegreeForOps(prof.opsDone);
                string line = "Trauma_MadScience_OpsLine".Translate(prof.opsDone);
                if (deg > 0) line += " · " + ("Trauma_MadScience_Tier" + deg).Translate();
                Widgets.Label(new Rect(rect.x, y, rect.width, TagRowH), line);
                y += TagRowH;
            }

            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();
            if (watcher != null && pawn.Map?.mapPawns != null)
            {
                Pawn bestFriend = null, worstClash = null;
                float best = 0f, worst = 0f;
                foreach (Pawn other in pawn.Map.mapPawns.FreeColonistsSpawned)
                {
                    if (other == pawn || !PersonalityModulation.IsSubject(other)) continue;
                    PersonalityProfile op = watcher.GetProfile(other);
                    if (op == null) continue;
                    float s = PersonalityCompat.Score(prof, op);
                    if (s > best) { best = s; bestFriend = other; }
                    if (s < worst) { worst = s; worstClash = other; }
                }
                if (bestFriend != null && best >= PersonalityCompat.MildThreshold)
                {
                    GUI.color = new Color(0.55f, 0.82f, 0.45f);
                    Widgets.Label(new Rect(rect.x, y, rect.width, TagRowH), "Trauma_Psy_Affinity".Translate(bestFriend.LabelShortCap));
                    y += TagRowH;
                }
                if (worstClash != null && worst <= -PersonalityCompat.MildThreshold)
                {
                    GUI.color = new Color(0.86f, 0.42f, 0.36f);
                    Widgets.Label(new Rect(rect.x, y, rect.width, TagRowH), "Trauma_Psy_Clash".Translate(worstClash.LabelShortCap));
                    y += TagRowH;
                }
                GUI.color = Color.white;
            }

            Text.Font = GameFont.Small;
            return y;
        }
    }
}
