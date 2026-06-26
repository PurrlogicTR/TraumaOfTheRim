using Verse;

namespace TraumaOfTheRim
{
    // Libelles des tags de dimensions psychologiques (Module C).
    // Cles Keyed : Trauma_Psy_<Dimension>_Pos / _Neg.
    public static class PsychText
    {
        public static string TagLabel(PsychDimension dim, int sign) =>
            ("Trauma_Psy_" + dim + (sign >= 0 ? "_Pos" : "_Neg")).Translate();

        // A partir d'une cle de tag ("Empathy+" / "Empathy-").
        public static string TagLabelFromKey(string key)
        {
            if (key.NullOrEmpty()) return "";
            int sign = key.EndsWith("+") ? 1 : -1;
            string name = key.Substring(0, key.Length - 1);
            if (System.Enum.TryParse(name, out PsychDimension dim))
            {
                return TagLabel(dim, sign);
            }
            return "";
        }
    }
}
