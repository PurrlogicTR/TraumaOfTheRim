using HarmonyLib;
using Psyche;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Bipolaire INNE (Famille 4) : pose a la generation du pawn, jamais acquis en jeu.
    // Restreint a la faction joueur (colons de depart + naissances) pour ne pas faire
    // tourner le comp de cristallisation sur tous les raiders du monde.
    // Limite connue : les futurs colons recrutes (generes hors faction joueur) ne
    // recoivent pas la predisposition a la generation. A etendre si besoin (hook recrutement).
    [HarmonyPatch(typeof(PawnGenerator), nameof(PawnGenerator.GeneratePawn),
        new[] { typeof(PawnGenerationRequest) })]
    public static class Patch_PawnGenerator_InnateBipolar
    {
        public static void Postfix(PawnGenerationRequest request, Pawn __result)
        {
            Pawn p = __result;
            if (p?.health == null || p.story == null) return;
            if (p.RaceProps == null || !p.RaceProps.Humanlike || !p.RaceProps.IsFlesh) return;
            if (!p.DevelopmentalStage.Adult()) return;

            bool playerSide = request.Context == PawnGenerationContext.PlayerStarter
                || (p.Faction != null && p.Faction.IsPlayer);
            if (!playerSide) return;

            if (!Rand.Chance(TraumaMod.Settings.innateBipolarChance)) return;

            HediffDef def = TraumaDefOf.Trauma_Bipolar;
            if (def == null || p.health.hediffSet.HasHediff(def)) return;

            p.health.AddHediff(def);
        }
    }

    // Bipolaire inne pour les RECRUES : un pawn qui rejoint la faction joueur peut
    // reveler une predisposition bipolaire. Couvre les colons recrutes (la generation
    // ne les marque pas, generes hors faction joueur). Pas de lettre : c'est inne.
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.SetFaction))]
    public static class Patch_Pawn_SetFaction_Bipolar
    {
        // SetFaction vers la faction actuelle sort tot (warning vanilla) : le postfix tourne
        // quand meme, il ne doit pas relancer le tirage pour un colon deja dans la faction.
        public static void Prefix(Pawn __instance, Faction newFaction, out bool __state)
        {
            __state = __instance != null && __instance.Faction != newFaction;
        }

        public static void Postfix(Pawn __instance, Faction newFaction, bool __state)
        {
            if (!__state || newFaction == null || !newFaction.IsPlayer) return;
            Pawn p = __instance;
            if (p?.health == null || p.story == null) return;
            if (p.RaceProps == null || !p.RaceProps.Humanlike || !p.RaceProps.IsFlesh) return;
            if (!p.DevelopmentalStage.Adult()) return;
            if (!Rand.Chance(TraumaMod.Settings.innateBipolarChance)) return;

            HediffDef def = TraumaDefOf.Trauma_Bipolar;
            if (def == null || p.health.hediffSet.HasHediff(def)) return;
            p.health.AddHediff(def);
        }
    }

    // Culpabilite du survivant (Famille 2, evenementiel) : la mort d'un pawn frappe
    // les colons qui avaient un lien fort avec lui (parente/romance proche, ou simple
    // forte estime). Une condition acquise deja active est aggravee au lieu d'en empiler une autre.
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_Pawn_Kill_SurvivorGuilt
    {
        // Volontairement bas : la culpabilite du survivant doit rester ponctuelle (~1 fois
        // sur 10 par proche lie), pas automatique. Module ensuite par l'empathie (0.15..1.6) :
        // tres rare chez un brutal, un peu plus probable chez un compatissant.
        private const float SurvivorGuiltChance = 0.10f;
        private const float BondImportance = 20f;
        private const int BondOpinion = 20;

        public static void Postfix(Pawn __instance, DamageInfo? dinfo)
        {
            Pawn dead = __instance;
            if (dead?.RaceProps == null || !dead.RaceProps.Humanlike) return;

            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();

            // Lien acte->caractere : tuer un humanlike endurcit le tueur (Compassion -> Brutalite).
            if (watcher != null && dinfo.HasValue && dinfo.Value.Instigator is Pawn killer
                && killer != dead && killer.IsColonist)
            {
                watcher.DriftFacet(killer, TraumaPsycheDefOf.Psyche_Facet_Compassion, -0.05f);
            }

            HediffDef guilt = TraumaDefOf.Trauma_SurvivorGuilt;
            if (guilt == null) return;

            foreach (Pawn observer in PawnsFinder.AllMaps_FreeColonistsSpawned)
            {
                if (observer == dead) continue;
                if (!HadStrongBond(observer, dead)) continue;

                // Lien caractere->trauma : la compassion module la vulnerabilite a la
                // culpabilite du survivant. Un Compatissant y plonge plus, un Brutal y echappe.
                float empathy = observer.Node(TraumaPsycheDefOf.Psyche_Node_Compassion);
                float chance = SurvivorGuiltChance * Mathf.Clamp(1f + empathy * 0.8f, 0.15f, 1.6f);
                if (!Rand.Chance(chance)) continue;

                TraumaTriggers.TryAddSpecific(observer, guilt, "Trauma_Cause_Loss");
            }
        }

        private static bool HadStrongBond(Pawn observer, Pawn dead)
        {
            if (observer.relations == null) return false;

            foreach (DirectPawnRelation rel in observer.relations.DirectRelations)
            {
                if (rel.otherPawn == dead && rel.def != null && rel.def.importance >= BondImportance)
                {
                    return true;
                }
            }
            return observer.relations.OpinionOf(dead) >= BondOpinion;
        }
    }
}
