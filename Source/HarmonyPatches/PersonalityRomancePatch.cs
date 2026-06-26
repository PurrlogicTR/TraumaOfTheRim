using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // La compatibilite de personnalite (Module C) module la chance de tentative amoureuse :
    // profils proches -> plus probable, opposes -> moins. Postfix additif sur le poids de
    // selection de l'interaction de romance. Borne pour ne jamais annuler totalement.
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.RandomSelectionWeight))]
    public static class Patch_Romance_PersonalityCompat
    {
        public static void Postfix(ref float __result, Pawn initiator, Pawn recipient)
        {
            if (!TraumaMod.Settings.enablePersonality || __result <= 0f) return;

            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();
            PersonalityProfile a = watcher?.GetProfile(initiator);
            PersonalityProfile b = watcher?.GetProfile(recipient);
            if (a == null || b == null) return;

            float score = PersonalityCompat.Score(a, b);
            __result *= Mathf.Clamp(1f + score * 0.6f, 0.2f, 1.8f);
        }
    }
}
