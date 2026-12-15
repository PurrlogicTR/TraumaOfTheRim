using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Clic droit sur un pawn EN CRISE (mental break) avec un colon selectionne :
    // option "Try to calm down". Decouvert automatiquement (pas de Harmony).
    // Le psy va vers la cible et tente de la calmer (faible chance de base, modulee
    // par le Social) -> voir JobDriver_CalmDown.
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
            // Un animal enrage (manhunter) est aussi "en etat mental" : on ne raisonne
            // qu'un humanlike, sinon un colon sociable apaisait une meute a la parole.
            if (clickedPawn.RaceProps == null || !clickedPawn.RaceProps.Humanlike) return null;
            // Un raider en berserk n'est pas un colon a apaiser, et un colon incapable de Social ne peut pas parler.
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
