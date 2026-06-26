using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Module D : la maitrise du chirurgien monte avec les operations sombres realisees.
    // Bonus lisse et plafonne sur MedicalSurgerySuccessChance. Greffe sur le StatDef vanilla
    // via Patches/Patch_SurgeonMastery.xml. Lecture SEULE du profil (jamais de seed ici).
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

            PersonalityProfile prof = GameComponent_TraumaWatcher.Get()?.GetProfile(p);
            if (prof == null || prof.opsDone <= 0) return 0f;
            return MadScience.SurgeryMasteryBonus(prof.opsDone);
        }
    }
}
