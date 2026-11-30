namespace TraumaOfTheRim.Core
{
    public static class TraumaRecurrencePolicy
    {
        public static bool IsCompatible(TraumaCauseFamily activeFamily, TraumaCauseFamily incomingFamily)
            => activeFamily != TraumaCauseFamily.Innate && activeFamily == incomingFamily;
    }
}
