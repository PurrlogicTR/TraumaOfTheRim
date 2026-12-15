using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Non letal par construction : blessures bornees sur des parties non vitales,
    // jamais DamageUntilDead ni SimulateKilled.
    public class MentalState_SelfHarmCrisis : MentalState
    {
        private const int HarmIntervalMin = 2500;
        private const int HarmIntervalMax = 6000;

        private const int HarmsBeforeStop = 3;

        private const float HarmDamageMin = 4f;
        private const float HarmDamageMax = 9f;

        private int ticksToNextHarm = -1;
        private int harmsDone;

        public override RandomSocialMode SocialModeMax() => RandomSocialMode.Off;

        public override void PostStart(string reason)
        {
            base.PostStart(reason);

            // RecoverFromState n'est pas fiable dans PostStart : on neutralise au tick suivant.
            if (!SelfHarmEnabled)
            {
                return;
            }

            ticksToNextHarm = Rand.Range(HarmIntervalMin, HarmIntervalMax);
        }

        public override void MentalStateTick(int delta)
        {
            base.MentalStateTick(delta);

            if (!SelfHarmEnabled)
            {
                RecoverFromState();
                return;
            }

            if (harmsDone >= HarmsBeforeStop)
            {
                RecoverFromState();
                return;
            }

            if (pawn.Downed || pawn.Dead)
            {
                return;
            }

            ticksToNextHarm -= delta;
            if (ticksToNextHarm <= 0)
            {
                DoControlledSelfHarm();
                harmsDone++;
                ticksToNextHarm = Rand.Range(HarmIntervalMin, HarmIntervalMax);
            }
        }

        private void DoControlledSelfHarm()
        {
            BodyPartRecord part = PickNonVitalPart();

            float amount = Rand.Range(HarmDamageMin, HarmDamageMax);
            var dinfo = new DamageInfo(
                DamageDefOf.Cut,
                amount,
                armorPenetration: 0f,
                angle: -1f,
                instigator: pawn,
                hitPart: part,
                weapon: null,
                category: DamageInfo.SourceCategory.ThingOrUnknown);

            pawn.TakeDamage(dinfo);
        }

        // Fallback null : le moteur choisit une partie superficielle.
        private BodyPartRecord PickNonVitalPart()
        {
            List<BodyPartRecord> candidates = pawn.health.hediffSet
                .GetNotMissingParts()
                .Where(p => p.def.tags.NullOrEmpty()
                            && p.depth == BodyPartDepth.Outside
                            && (p.def.hitPoints <= 0 || p.def.hitPoints > 8))
                .ToList();

            return candidates.RandomElementWithFallback(null);
        }

        private static bool SelfHarmEnabled =>
            TraumaMod.Settings == null || TraumaMod.Settings.enableSelfHarm;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ticksToNextHarm, "ticksToNextHarm", -1);
            Scribe_Values.Look(ref harmsDone, "harmsDone", 0);
        }
    }
}
