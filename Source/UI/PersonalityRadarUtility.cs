using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Radar (heptagone) de la personnalite : les 7 traits d'un coup (4 axes B + 3
    // dimensions C), meme ceux sans tag. Chaque spoke : centre = pole negatif, bord =
    // pole positif, milieu = neutre. La FORME montre la psyche en un coup d'oeil.
    public static class PersonalityRadarUtility
    {
        private static readonly Color RingColor = new Color(0.32f, 0.32f, 0.32f);
        private static readonly Color MidRing = new Color(0.22f, 0.22f, 0.22f);
        private static readonly Color SpokeColor = new Color(0.26f, 0.26f, 0.26f);
        private static readonly Color FillLine = new Color(0.45f, 0.62f, 0.80f);
        private static readonly Color Dot = new Color(0.66f, 0.80f, 0.96f);
        private static readonly Color LabelColor = new Color(0.78f, 0.78f, 0.78f);

        private struct Spoke
        {
            public string label;
            public float value; // -1..+1
            public Spoke(string label, float value) { this.label = label; this.value = value; }
        }

        // Dessine le radar et renvoie la hauteur consommee.
        public static float Draw(Rect rect, PersonalityProfile prof, float y, float size)
        {
            Spoke[] spokes = Spokes(prof);
            int n = spokes.Length;
            float r = size / 2f;
            Vector2 c = new Vector2(rect.x + rect.width / 2f, y + r);

            Vector2 Vert(int i, float frac)
            {
                float ang = (-90f + i * 360f / n) * Mathf.Deg2Rad;
                return new Vector2(c.x + Mathf.Cos(ang) * r * frac, c.y + Mathf.Sin(ang) * r * frac);
            }

            // Grille : anneau exterieur (max), anneau median (neutre), rayons.
            for (int i = 0; i < n; i++)
            {
                Widgets.DrawLine(Vert(i, 1f), Vert((i + 1) % n, 1f), RingColor, 1f);
                Widgets.DrawLine(Vert(i, 0.5f), Vert((i + 1) % n, 0.5f), MidRing, 1f);
                Widgets.DrawLine(c, Vert(i, 1f), SpokeColor, 1f);
            }

            // Polygone des valeurs.
            for (int i = 0; i < n; i++)
            {
                float fa = (spokes[i].value + 1f) / 2f;
                float fb = (spokes[(i + 1) % n].value + 1f) / 2f;
                Widgets.DrawLine(Vert(i, fa), Vert((i + 1) % n, fb), FillLine, 2f);
            }

            // Points + labels.
            Text.Font = GameFont.Tiny;
            for (int i = 0; i < n; i++)
            {
                float f = (spokes[i].value + 1f) / 2f;
                Vector2 p = Vert(i, f);
                Widgets.DrawBoxSolid(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f), Dot);

                Vector2 lp = Vert(i, 1.22f);
                Rect lr = new Rect(lp.x - 46f, lp.y - 9f, 92f, 18f);
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = LabelColor;
                Widgets.Label(lr, spokes[i].label);
            }
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            return size + 28f;
        }

        private static Spoke[] Spokes(PersonalityProfile p) => new[]
        {
            new Spoke("Trauma_Pers_Resilience".Translate(), p.resilience),
            new Spoke("Trauma_Pers_Temperament".Translate(), p.temperament),
            new Spoke("Trauma_Pers_Sociability".Translate(), p.sociability),
            new Spoke("Trauma_Pers_Optimism".Translate(), p.optimism),
            new Spoke("Trauma_Psy_Empathy".Translate(), p.empathy),
            new Spoke("Trauma_Psy_Honesty".Translate(), p.honesty),
            new Spoke("Trauma_Psy_Ambition".Translate(), p.ambition)
        };
    }
}
