using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    public class FloatMenuOptionProvider_CalmDown : FloatMenuOptionProvider
    {
        protected override bool Drafted => false;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            Pawn psy = context.FirstSelectedPawn;
            if (psy == null || clickedPawn == psy) return null;
            if (!clickedPawn.InMentalState || clickedPawn.MentalState == null) return null;
            // Un manhunter est aussi en etat mental : sans ce filtre, un colon apaisait une meute.
            if (clickedPawn.RaceProps == null || !clickedPawn.RaceProps.Humanlike) return null;
            if (clickedPawn.HostileTo(psy) || psy.WorkTagIsDisabled(WorkTags.Social)) return null;

            string label = "Trauma_CalmAttempt".Translate(clickedPawn.LabelShort);

            if (!psy.CanReach(clickedPawn, PathEndMode.Touch, Danger.Deadly))
                return new FloatMenuOption(label + " (" + "NoPath".Translate() + ")", null);
            if (!psy.CanReserve(clickedPawn))
                return new FloatMenuOption(label + " (" + "Reserved".Translate() + ")", null);

            return FloatMenuUtility.DecoratePrioritizedTask(
                new FloatMenuOption(label, delegate
                {
                    Job job = JobMaker.MakeJob(TraumaDefOf.Trauma_CalmDown, clickedPawn);
                    psy.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }),
                psy, clickedPawn);
        }
    }
}
