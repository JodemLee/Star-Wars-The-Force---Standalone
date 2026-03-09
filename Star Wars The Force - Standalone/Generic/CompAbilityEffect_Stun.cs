using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Utilities;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Generic
{
    internal class CompAbilityEffect_Stun : CompAbilityEffect_WithParentDuration
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (target.HasThing)
            {
                base.Apply(target, dest);
                if (target.Thing is Pawn pawn)
                {
                    pawn.stances.stunner.StunFor(GetDurationSeconds(pawn).SecondsToTicks(), parent.pawn, addBattleLog: false);
                }
            }
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            base.AICanTargetNow(target);

            if (!Force_ModSettings.forceUsageHardMode)
                return false;

            if (target.Pawn == null || target.Pawn.ThingID == parent.pawn.ThingID)
                return false;

            if (target.Pawn.Faction != null && parent.pawn.Faction != null &&
                !target.Pawn.Faction.HostileTo(parent.pawn.Faction))
                return false;

            if (target.Pawn.stances.stunner.StunTicksLeft > 5)
                return false;

            return true;
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            return base.CanApplyOn(target, dest) &&
                   target.HasThing &&
                   target.Thing is Pawn pawn &&
                   pawn != parent.pawn;
        }

        public LocalTargetInfo GetAITarget()
        {
            if (!Force_ModSettings.forceUsageHardMode || !ForceAIUtility.ShouldUseAILogic(parent.pawn))
                return LocalTargetInfo.Invalid;

            var caster = parent.pawn;
            float range = parent.def.verbProperties.range;

            var enemies = ForceAIUtility.GetEnemiesInRange(caster, range)
                .Where(p => CanApplyOn(new LocalTargetInfo(p), LocalTargetInfo.Invalid))
                .ToList();

            if (enemies.Count == 0)
                return LocalTargetInfo.Invalid;

            var scoredTargets = new List<(Pawn pawn, float score)>();

            foreach (var enemy in enemies)
            {
                float score = CalculateTargetScore(enemy);
                scoredTargets.Add((enemy, score));
            }

            var bestTarget = scoredTargets
                .OrderByDescending(x => x.score)
                .FirstOrDefault();

            return bestTarget.pawn != null ? new LocalTargetInfo(bestTarget.pawn) : LocalTargetInfo.Invalid;
        }

        private float CalculateTargetScore(Pawn target)
        {
            float score = 100f;
            var caster = parent.pawn;
            float range = parent.def.verbProperties.range;
            float distanceToTarget = target.Position.DistanceTo(caster.Position);

            var skilledShooter = ForceAIUtility.FindSkilledShooter(caster, range, 8);
            if (skilledShooter == target)
                score *= 2.5f;

            var skilledMelee = ForceAIUtility.FindSkilledMelee(caster, range, 8);
            if (skilledMelee == target)
            {
                score *= 2.0f;
                if (distanceToTarget < 5f)
                    score *= 1.5f;
            }

            if (ForceAIUtility.IsInCover(target.Position, caster.Map))
                score *= 1.6f;

            if (ForceAIUtility.IsNearWall(target.Position, caster.Map))
                score *= 1.4f;

            var woundedEnemy = ForceAIUtility.FindWoundedEnemy(caster, range, 0.5f);
            if (woundedEnemy == target)
                score *= 1.3f;

            if (ForceAIUtility.IsMeleeUser(target) && distanceToTarget < 7f)
                score *= 1.5f;

            var clusters = ForceAIUtility.FindEnemyClusters(caster, range, 2);
            foreach (var cluster in clusters)
            {
                if (cluster.enemies.Contains(target))
                {
                    if (cluster.enemies.Count >= 3)
                        score *= 1.7f;
                    else
                        score *= 1.3f;
                    break;
                }
            }

            if (target.CurJob != null)
            {
                if (target.CurJob.def == JobDefOf.AttackMelee ||
                    target.CurJob.def == JobDefOf.AttackStatic)
                {
                    score *= 1.8f;
                }

                if (target.CurJob.def == JobDefOf.Flee)
                    score *= 1.5f;
            }

            if (target.stances.stunner.StunTicksLeft > 0)
                score *= 0.1f;

            float distanceFactor = 1f - (distanceToTarget / range);
            score *= (0.7f + distanceFactor * 0.6f);

            if (target.CurJob?.targetA.Thing == caster)
                score *= 1.4f;

            return Mathf.Max(score, 0);
        }

        public override Window ConfirmationDialog(LocalTargetInfo target, Action confirmAction)
        {
            if (ForceAIUtility.ShouldUseAILogic(parent.pawn))
                return null;

            return base.ConfirmationDialog(target, confirmAction);
        }
    }
}