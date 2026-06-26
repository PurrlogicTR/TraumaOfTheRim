using Verse;

namespace TraumaOfTheRim
{
    // Resolution des libelles traduits des axes et des poles de personnalite.
    // Cles Keyed : Trauma_Pers_<Axis>, Trauma_Pers_<Axis>_Pos, Trauma_Pers_<Axis>_Neg.
    public static class PersonalityText
    {
        public static string AxisLabel(PersonalityAxis axis) =>
            ("Trauma_Pers_" + axis).Translate();

        // sign > 0 = pole positif, sign < 0 = pole negatif.
        public static string PoleLabel(PersonalityAxis axis, int sign)
        {
            string suffix = sign >= 0 ? "_Pos" : "_Neg";
            return ("Trauma_Pers_" + axis + suffix).Translate();
        }

        // A partir d'une cle d'extreme ("Resilience+" / "Resilience-").
        public static string PoleLabelFromKey(string key)
        {
            if (key.NullOrEmpty()) return "";
            int sign = key.EndsWith("+") ? 1 : -1;
            string axisName = key.Substring(0, key.Length - 1);
            if (System.Enum.TryParse(axisName, out PersonalityAxis axis))
            {
                return PoleLabel(axis, sign);
            }
            return "";
        }
    }
}
