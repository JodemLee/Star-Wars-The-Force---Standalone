using RimWorld;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Utilities;
using Verse;

namespace TheForce_Standalone.Telekinesis
{
    internal class CompAbilityEffect_ForceAttract : CompAbilityEffect
    {
        private float maxPullDistance = 10f;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (Force_ModSettings.forceUsageHardMode && ForceAIUtility.ShouldUseAILogic(parent.pawn))
            {
                if (!ShouldUseAttractNow())
                    return;
            }

            if (!target.IsValid || parent.pawn.Map == null) return;

            var things = ThingsInRange();
            foreach (Thing thing in things)
            {
                if (thing is Pawn targetPawn && thing != parent.pawn)
                {
                    IntVec3 pullPosition = TelekinesisUtility.CalculatePullPosition(
                        parent.pawn.Position,
                        targetPawn.Position,
                        maxPullDistance,
                        parent.pawn.Map
                    );

                    TelekinesisUtility.LaunchPawn(
                        targetPawn,
                        pullPosition,
                        parent,
                        ForceDefOf.Force_ThrownPawnAttract,
                        parent.pawn.Map,
                        false,
                        null
                    );
                }
            }
        }

        private bool ShouldUseAttractNow()
        {
            var caster = parent.pawn;
            var map = caster.Map;
            float radius = parent.def.EffectRadius;

            if (map == null) return false;

            var enemiesInRange = ForceAIUtility.GetEnemiesInRange(caster, radius);

            if (enemiesInRange.Count < 2)
                return false;

            var isMeleeUser = ForceAIUtility.IsMeleeUser(caster);

            if (isMeleeUser)
            {
                var rangedEnemies = enemiesInRange
                    .Where(p => ForceAIUtility.HasRangedWeapon(p))
                    .Count();

                if (rangedEnemies >= 1)
                    return true;
            }
            else
            {
                var enemiesNotInCover = enemiesInRange
                    .Where(p => !ForceAIUtility.IsInCover(p.Position, map))
                    .Count();

                if (enemiesNotInCover >= 2)
                    return true;
            }

            var enemiesNearWalls = enemiesInRange
                .Count(p => ForceAIUtility.IsNearWall(p.Position, map));

            if (enemiesNearWalls >= 2)
                return true;

            return false;
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            return base.CanApplyOn(target, dest) && Valid(target);
        }

        private List<Thing> ThingsInRange()
        {
            try
            {
                IEnumerable<Thing> thingsInRange = GenRadial.RadialDistinctThingsAround(
                    parent.pawn.Position,
                    parent.pawn.Map,
                    parent.def.EffectRadius,
                    useCenter: true);
                var result = new List<Thing>(thingsInRange);
                return result;
            }
            catch
            {
                return new List<Thing>();
            }
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            if (!base.Valid(target, showMessages))
            {
                return false;
            }

            if (target.Thing is not Pawn)
            {
                return false;
            }

            return true;
        }
    }
}