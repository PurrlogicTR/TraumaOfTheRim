using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Purement informatif : la logique vit dans GameComponent_TraumaWatcher.
    public class Need_Stability : Need
    {
        public Need_Stability(Pawn pawn) : base(pawn) { }

        public override void SetInitialLevel() => CurLevel = 1f;

        public override void NeedInterval()
        {
            GameComponent_TraumaWatcher comp = GameComponent_TraumaWatcher.Get();
            float pressure = comp != null ? comp.HighestPressure01(pawn) : 0f;
            CurLevel = 1f - pressure;
        }

        public override string GetTipString()
        {
            string baseTip = base.GetTipString();
            string report = GameComponent_TraumaWatcher.Get()?.PressureReport(pawn);
            return report.NullOrEmpty() ? baseTip : baseTip + "\n\n" + report;
        }
    }
}
