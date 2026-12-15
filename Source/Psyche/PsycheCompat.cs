using Verse;

namespace Psyche
{
    // Le Core expose seulement le fait ; la decision appartient au consumer Trauma.
    [StaticConstructorOnStartup]
    public static class PsycheCompat
    {
        public static readonly bool RimpsycheLoaded = DetectRimpsyche();

        private static bool DetectRimpsyche()
        {
            foreach (ModContentPack mod in LoadedModManager.RunningMods)
            {
                if (mod?.PackageId == null) continue;
                string id = mod.PackageId.ToLowerInvariant();
                if (id.Contains("rimpsyche") || id.Contains("maux36")) return true;
            }
            return false;
        }
    }
}
