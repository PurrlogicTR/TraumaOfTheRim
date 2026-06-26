using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Module la stat MentalBreakThreshold selon la personnalite : un Endurci craque
    // moins (seuil abaisse), un Fragile/Volcanique craque plus (seuil releve).
    // Greffe sur le StatDef vanilla via Patches/Personality_MentalBreak.xml.
    // Lecture SEULE du profil (jamais de seed ici : pas de Rand hors tick).
    public class StatPart_Personality : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            float off = OffsetFor(req);
            if (off != 0f) val += off;
        }

        public override string ExplanationPart(StatRequest req)
        {
            float off = OffsetFor(req);
            if (off == 0f) return null;
            return "Trauma_Pers_Header".Translate() + ": " + off.ToStringByStyle(ToStringStyle.PercentZero, ToStringNumberSense.Offset);
        }

        private static float OffsetFor(StatRequest req)
        {
            if (!TraumaMod.Settings.enablePersonality) return 0f;
            if (!req.HasThing || !(req.Thing is Pawn p)) return 0f;

            PersonalityProfile prof = GameComponent_TraumaWatcher.Get()?.GetProfile(p);
            return PersonalityModulation.MentalBreakThresholdOffset(prof);
        }
    }
}
