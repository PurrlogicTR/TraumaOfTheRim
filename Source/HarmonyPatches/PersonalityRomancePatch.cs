using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Borne pour ne jamais annuler totalement la tentative amoureuse.
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.RandomSelectionWeight))]
    public static class Patch_Romance_PersonalityCompat
    {
        public static void Postfix(ref float __result, Pawn initiator, Pawn recipient)
        {
            if (!TraumaMod.Settings.enablePersonality || __result <= 0f) return;

            if (!PersonalityModulation.IsSubject(initiator) || !PersonalityModulation.IsSubject(recipient)) return;

            float score = PersonalityCompat.Score(initiator, recipient);
            __result *= Mathf.Clamp(1f + score * 0.6f, 0.2f, 1.8f);
        }
    }
}
