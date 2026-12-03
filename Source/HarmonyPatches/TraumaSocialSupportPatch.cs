using HarmonyLib;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    [HarmonyPatch(typeof(Pawn_InteractionsTracker), nameof(Pawn_InteractionsTracker.TryInteractWith))]
    public static class Patch_Interaction_SocialSupport
    {
        private const int CloseOpinion = 20;

        public struct InteractionState
        {
            public Pawn initiator;
            public Pawn recipient;
            public HediffComp_Trauma initiatorCondition;
            public HediffComp_Trauma recipientCondition;
            public int initiatorOpinion;
            public int recipientOpinion;
        }

        public static void Prefix(Pawn ___pawn, Pawn recipient, ref InteractionState __state)
        {
            HediffComp_Trauma initiatorCondition = ActiveCondition(___pawn);
            HediffComp_Trauma recipientCondition = ActiveCondition(recipient);
            if (initiatorCondition == null && recipientCondition == null) return;

            __state = new InteractionState
            {
                initiator = ___pawn,
                recipient = recipient,
                initiatorCondition = initiatorCondition,
                recipientCondition = recipientCondition,
                initiatorOpinion = initiatorCondition != null ? Opinion(___pawn, recipient) : int.MinValue,
                recipientOpinion = recipientCondition != null ? Opinion(recipient, ___pawn) : int.MinValue
            };
        }

        public static void Postfix(bool __result, InteractionState __state)
        {
            if (!__result || __state.initiator == null || __state.recipient == null) return;

            TrySupport(
                __state.initiatorCondition,
                __state.recipient,
                __state.initiatorOpinion,
                Opinion(__state.initiator, __state.recipient));
            TrySupport(
                __state.recipientCondition,
                __state.initiator,
                __state.recipientOpinion,
                Opinion(__state.recipient, __state.initiator));
        }

        private static void TrySupport(HediffComp_Trauma condition, Pawn supporter, int opinionBefore, int opinionAfter)
        {
            if (condition == null || opinionBefore < CloseOpinion || opinionAfter < opinionBefore) return;
            condition.TryGrantSocialSupport(supporter);
        }

        private static HediffComp_Trauma ActiveCondition(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return null;

            for (int i = 0; i < pawn.health.hediffSet.hediffs.Count; i++)
            {
                HediffComp_Trauma comp = pawn.health.hediffSet.hediffs[i].TryGetComp<HediffComp_Trauma>();
                if (comp != null && !comp.IsInnate) return comp;
            }
            return null;
        }

        private static int Opinion(Pawn pawn, Pawn other)
            => pawn?.relations != null && other != null ? pawn.relations.OpinionOf(other) : int.MinValue;
    }
}
