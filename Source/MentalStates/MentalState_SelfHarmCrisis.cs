using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Crise aigue d'automutilation. CADRE MATURE, RARE, NON LETAL PAR CONSTRUCTION.
    //
    // Conception :
    //   - Le pawn s'inflige des blessures BORNEES, sur des parties NON vitales,
    //     a intervalle, avec un CAP DUR sur le nombre de blessures.
    //   - On n'appelle JAMAIS DamageUntilDead ni SimulateKilled. La mort ne peut
    //     survenir que de facon emergente (saignement non soigne par le joueur),
    //     jamais par un appel scripte.
    //   - recoverFromDowned / recoverFromSleep sont a true cote XML : une mise a
    //     terre ou une arrestation stoppe la crise, comme tout break vanilla.
    //   - Toggle joueur : si enableSelfHarm est false, l'etat se termine
    //     immediatement sans aucune blessure (cadre de confort).
    public class MentalState_SelfHarmCrisis : MentalState
    {
        // Fenetre entre deux blessures (ticks). ~0.5 a 1 jour de jeu : la crise
        // n'inflige que quelques blessures, espacees, jamais une rafale.
        private const int HarmIntervalMin = 2500;
        private const int HarmIntervalMax = 6000;

        // Cap dur du nombre total de blessures sur la duree de la crise.
        private const int HarmsBeforeStop = 3;

        // Bornes du dommage par blessure. Cut modere : douloureux et saignant,
        // mais tres loin du seuil letal sur un membre non vital.
        private const float HarmDamageMin = 4f;
        private const float HarmDamageMax = 9f;

        private int ticksToNextHarm = -1;
        private int harmsDone;

        // Le pawn ne socialise pas pendant la crise (repli sur soi).
        public override RandomSocialMode SocialModeMax() => RandomSocialMode.Off;

        public override void PostStart(string reason)
        {
            base.PostStart(reason);

            // Garde-fou toggle : si le palier est desactive, on ne fait rien et on
            // sort proprement au tick suivant (RecoverFromState ne peut pas etre
            // appele de maniere fiable dans PostStart avant l'enregistrement de
            // l'etat, donc on neutralise via le tick).
            if (!SelfHarmEnabled)
            {
                return;
            }

            ticksToNextHarm = Rand.Range(HarmIntervalMin, HarmIntervalMax);
        }

        public override void MentalStateTick(int delta)
        {
            base.MentalStateTick(delta);

            // Toggle off : neutralisation totale, aucune blessure.
            if (!SelfHarmEnabled)
            {
                RecoverFromState();
                return;
            }

            // Cap dur atteint : la crise se resorbe d'elle-meme.
            if (harmsDone >= HarmsBeforeStop)
            {
                RecoverFromState();
                return;
            }

            // Securite : si le pawn ne peut plus agir (deja a terre), laisser la
            // recovery vanilla (recoverFromDowned) faire son travail.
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

        // Blessure unique, bornee, sur un membre non vital. Jamais sur le cerveau,
        // le coeur, le foie, etc. : on filtre sur les parties vitales.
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

        // Selection d'une partie non manquante et NON vitale. Fallback null = laisser
        // le moteur choisir une partie superficielle (jamais un coup au cerveau cible).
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
