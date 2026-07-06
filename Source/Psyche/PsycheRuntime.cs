namespace Psyche
{
    // Master-switch runtime du Core. Un consumer (ex. Trauma) le bind sur son propre
    // toggle. Defaut true : le Core fonctionne seul s'il est extrait en mod separe. Lu
    // par les effets de stat (StatPart_Psyche) et le multiplicateur d'humeur
    // (Patch_ThoughtHandler_MoodOffsetOfGroup) ; quand false, les deux sont inertes.
    public static class PsycheRuntime
    {
        public static bool Enabled = true;
    }
}
