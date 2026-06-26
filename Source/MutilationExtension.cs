using Verse;

namespace TraumaOfTheRim
{
    // Module D (Slice 3). Porte le HediffDef pose par Recipe_Mutilation, pour reutiliser un
    // seul worker sur plusieurs operations de mutilation (acide, estropier, ...).
    public class MutilationExtension : DefModExtension
    {
        public HediffDef hediff;
    }
}
