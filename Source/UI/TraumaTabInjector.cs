using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Additif : ajoute a une liste existante, sans Harmony ; couvre aussi les races HAR.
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
                if (def.inspectorTabs.Contains(tabType)) continue;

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
