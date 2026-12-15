using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Greffe via Patches/Patch_SurgeonMastery.xml. Lecture seule : pas de seed hors tick.
    public class StatPart_SurgeonMastery : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            float off = BonusFor(req);
            if (off != 0f) val += off;
        }

        public override string ExplanationPart(StatRequest req)
        {
            float off = BonusFor(req);
            if (off == 0f) return null;
            return "Trauma_MadScience_Mastery".Translate() + ": "
                + off.ToStringByStyle(ToStringStyle.PercentZero, ToStringNumberSense.Offset);
        }

        private static float BonusFor(StatRequest req)
        {
            if (!TraumaMod.Settings.enablePersonality) return 0f;
            if (!req.HasThing || !(req.Thing is Pawn p)) return 0f;

            int ops = GameComponent_TraumaWatcher.Get()?.GetSurgeonOps(p) ?? 0;
            if (ops <= 0) return 0f;
            return MadScience.SurgeryMasteryBonus(ops);
        }
    }
}
