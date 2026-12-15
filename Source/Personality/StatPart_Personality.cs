using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Greffe via Patches/Personality_MentalBreak.xml. Lecture seule : pas de seed (Rand) hors tick.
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

            return PersonalityModulation.MentalBreakThresholdOffset(p);
        }
    }
}
