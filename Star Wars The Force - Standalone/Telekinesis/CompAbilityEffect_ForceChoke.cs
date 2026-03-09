using RimWorld;
using System.Linq;
using TheForce_Standalone.Utilities;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Telekinesis
{
    internal class CompAbilityEffect_ForceChoke : CompAbilityEffect
    {
        public float GetPowerForPawn()
        {
            return 5f;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (Force_ModSettings.forceUsageHardMode && ForceAIUtility.ShouldUseAILogic(parent.pawn))
            {
                target = GetAITarget();
            }

            if (!(target.Thing is Pawn targetPawn) || targetPawn.Dead || targetPawn.Destroyed)
                return;

            var neckParts = targetPawn.health.hediffSet.GetNotMissingParts(BodyPartHeight.Undefined, BodyPartDepth.Undefined)
                .Where(part => part.def.tags.Contains(BodyPartTagDefOf.BreathingPathway)).ToList();

            if (neckParts == null || neckParts.Count == 0)
                return;

            float damageAmount = GetPowerForPawn() * parent.pawn.GetStatValue(StatDefOf.PsychicSensitivity);

            foreach (var neckPart in neckParts)
            {
                DamageInfo damageInfo = new DamageInfo(DamageDefOf.Blunt, damageAmount, 0, -1, null, neckPart);
                targetPawn.TakeDamage(damageInfo);

                if (!targetPawn.Dead && !targetPawn.Destroyed)
                {
                    var flyer = (TelekinesisPawnFlyer)PawnFlyer.MakeFlyer(
                        ForceDefOf.Force_ChokedPawn,
                        targetPawn,
                        targetPawn.Position,
                        null,
                        null
                    );
                    flyer.ability = parent;
                    GenSpawn.Spawn(flyer, targetPawn.Position, parent.pawn.Map);
                }
            }
        }

        private LocalTargetInfo GetAITarget()
        {
            var caster = parent.pawn;
            float range = parent.def.verbProperties.range;

            // Choke prioritizes dangerous enemies that can be taken out of combat
            var target = ForceAIUtility.FindSkilledShooter(caster, range, 12)
                      ?? ForceAIUtility.FindSkilledMelee(caster, range, 12)
                      ?? ForceAIUtility.FindEnemyWithValuableEquipment(caster, range, 500)
                      ?? ForceAIUtility.FindWoundedEnemy(caster, range, 0.7f)
                      ?? ForceAIUtility.FindEnemyNotInCover(caster, range)
                      ?? ForceAIUtility.FindNearestEnemy(caster, range);

            return target != null ? new LocalTargetInfo(target) : LocalTargetInfo.Invalid;
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            return base.CanApplyOn(target, dest) && Valid(target);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            if (!base.Valid(target, showMessages))
                return false;

            if (target.Thing == parent.pawn)
            {
                if (showMessages)
                    Messages.Message("CannotTargetSelf".Translate(), MessageTypeDefOf.RejectInput);
                return false;
            }

            return true;
        }
    }
}