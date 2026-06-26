using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Ajoute l'onglet Psyche a TOUS les pawns humanlike (vanilla + races moddees type HAR),
    // au demarrage, apres resolution des Defs. Purement additif : on ajoute a une liste
    // existante, on ne remplace rien, on ne patche aucune methode (zero Harmony, zero conflit).
    [StaticConstructorOnStartup]
    public static class TraumaTabInjector
    {
        static TraumaTabInjector()
        {
            Type tabType = typeof(ITab_Pawn_Trauma);

            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.race == null || !def.race.Humanlike) continue;

                if (def.inspectorTabs == null) def.inspectorTabs = new List<Type>();
                if (def.inspectorTabs.Contains(tabType)) continue; // idempotent

                // Position: juste apres l'onglet Sante (entre Sante et Besoins).
                int idx = def.inspectorTabs.IndexOf(typeof(ITab_Pawn_Health));
                int insertAt = idx >= 0 ? idx + 1 : def.inspectorTabs.Count;
                def.inspectorTabs.Insert(insertAt, tabType);

                if (def.inspectorTabsResolved == null) def.inspectorTabsResolved = new List<InspectTabBase>();
                int insertResolved = Math.Min(insertAt, def.inspectorTabsResolved.Count);
                def.inspectorTabsResolved.Insert(insertResolved, InspectTabManager.GetSharedInstance(tabType));
            }
        }
    }
}
