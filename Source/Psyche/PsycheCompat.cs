using Verse;

namespace Psyche
{
    // Detection de coexistence. Le Core reste neutre : il EXPOSE seulement le fait
    // qu'un autre mod de personnalite (Rimpsyche) tourne. La decision (alerte in-game,
    // toggle pour desactiver notre couche) appartient au consumer (Trauma), qui lit
    // RimpsycheLoaded sans que le Core ne depende de quoi que ce soit de Trauma.
    [StaticConstructorOnStartup]
    public static class PsycheCompat
    {
        // Vrai si Rimpsyche (Maux / jagerguy36) est charge. Resolu une fois au demarrage.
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
