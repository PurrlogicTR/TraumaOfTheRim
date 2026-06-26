using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Profil de personnalite d'un colon : 4 axes bipolaires -1..+1, plus la memoire
    // des extremes deja signales au joueur (pour ne pas spammer la meme bascule).
    // Serialise par colon dans GameComponent_TraumaWatcher.
    public class PersonalityProfile : IExposable
    {
        // |valeur| >= ce seuil = pole marque (affiche colore, signale une fois au joueur).
        public const float ExtremeThreshold = 0.85f;
        // En dessous de ce seuil, on "oublie" l'extreme signale (il pourra l'etre a nouveau
        // si l'axe rebascule). Hysteresis pour eviter le clignotement de notifications.
        public const float ReleaseThreshold = 0.6f;

        public float resilience;
        public float temperament;
        public float sociability;
        public float optimism;

        // Dimensions psychologiques riches (Module C) : valeurs cachees -1..+1, surfacees en tags.
        public float empathy;
        public float honesty;
        public float ambition;

        // Module D (Mad Scientist) : nombre d'operations sombres realisees PAR ce colon
        // en tant que chirurgien. Monte la maitrise (StatPart) et, par paliers, cristallise
        // le trait Trauma_MadScience. Chaque op pousse aussi l'Empathie (lien Module C).
        public int opsDone;

        // Cles des extremes deja annonces (ex. "Resilience+"), pour l'hysteresis.
        private List<string> announced = new List<string>();

        public float Get(PersonalityAxis axis)
        {
            switch (axis)
            {
                case PersonalityAxis.Resilience: return resilience;
                case PersonalityAxis.Temperament: return temperament;
                case PersonalityAxis.Sociability: return sociability;
                default: return optimism;
            }
        }

        public void Set(PersonalityAxis axis, float value)
        {
            value = Mathf.Clamp(value, -1f, 1f);
            switch (axis)
            {
                case PersonalityAxis.Resilience: resilience = value; break;
                case PersonalityAxis.Temperament: temperament = value; break;
                case PersonalityAxis.Sociability: sociability = value; break;
                default: optimism = value; break;
            }
        }

        // Decale un axe et renvoie le pole nouvellement franchi (a signaler), ou null.
        // Gere l'hysteresis : un extreme ne se re-signale pas tant qu'il n'est pas
        // d'abord retombe sous ReleaseThreshold.
        public string Nudge(PersonalityAxis axis, float delta)
        {
            float before = Get(axis);
            Set(axis, before + delta);
            float after = Get(axis);

            string posKey = axis + "+";
            string negKey = axis + "-";

            // Relachement : on oublie l'extreme si l'axe est revenu au calme.
            if (Mathf.Abs(after) < ReleaseThreshold)
            {
                announced.Remove(posKey);
                announced.Remove(negKey);
                return null;
            }

            if (after >= ExtremeThreshold && !announced.Contains(posKey))
            {
                announced.Add(posKey);
                return posKey;
            }
            if (after <= -ExtremeThreshold && !announced.Contains(negKey))
            {
                announced.Add(negKey);
                return negKey;
            }
            return null;
        }

        // Pole dominant d'un axe (-1, 0, +1) selon le seuil de marquage.
        public int Pole(PersonalityAxis axis)
        {
            float v = Get(axis);
            if (v >= ReleaseThreshold) return 1;
            if (v <= -ReleaseThreshold) return -1;
            return 0;
        }

        // --- Dimensions psychologiques (Module C) ------------------------------
        public float GetDim(PsychDimension dim)
        {
            switch (dim)
            {
                case PsychDimension.Empathy: return empathy;
                case PsychDimension.Honesty: return honesty;
                default: return ambition;
            }
        }

        public void SetDim(PsychDimension dim, float value)
        {
            value = Mathf.Clamp(value, -1f, 1f);
            switch (dim)
            {
                case PsychDimension.Empathy: empathy = value; break;
                case PsychDimension.Honesty: honesty = value; break;
                default: ambition = value; break;
            }
        }

        // Tag affiche : -1 / 0 / +1. 0 = pas de tag (dimension non marquee).
        public int DimTag(PsychDimension dim)
        {
            float v = GetDim(dim);
            if (v >= ReleaseThreshold) return 1;
            if (v <= -ReleaseThreshold) return -1;
            return 0;
        }

        // Decale une dimension ; renvoie la cle du tag nouvellement franchi (a signaler), ou null.
        public string NudgeDim(PsychDimension dim, float delta)
        {
            int before = DimTag(dim);
            SetDim(dim, GetDim(dim) + delta);
            int after = DimTag(dim);

            string posKey = dim + "+";
            string negKey = dim + "-";
            if (after == 0)
            {
                announced.Remove(posKey);
                announced.Remove(negKey);
                return null;
            }
            if (after == 1 && before != 1 && !announced.Contains(posKey)) { announced.Add(posKey); return posKey; }
            if (after == -1 && before != -1 && !announced.Contains(negKey)) { announced.Add(negKey); return negKey; }
            return null;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref resilience, "resilience", 0f);
            Scribe_Values.Look(ref temperament, "temperament", 0f);
            Scribe_Values.Look(ref sociability, "sociability", 0f);
            Scribe_Values.Look(ref optimism, "optimism", 0f);
            Scribe_Values.Look(ref empathy, "empathy", 0f);
            Scribe_Values.Look(ref honesty, "honesty", 0f);
            Scribe_Values.Look(ref ambition, "ambition", 0f);
            Scribe_Values.Look(ref opsDone, "opsDone", 0);
            Scribe_Collections.Look(ref announced, "announced", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && announced == null)
            {
                announced = new List<string>();
            }
        }
    }
}
