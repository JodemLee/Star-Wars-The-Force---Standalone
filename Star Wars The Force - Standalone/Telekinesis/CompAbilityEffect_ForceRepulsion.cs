using RimWorld;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Utilities;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Telekinesis
{
    internal class CompAbilityEffect_ForceRepulsion : CompAbilityEffect
    {
        private Force_ModSettings modSettings = new Force_ModSettings();
        public bool usePsycastStat = false;
        public int offsetMultiplier { get; set; }

        public CompAbilityEffect_ForceRepulsion()
        {
            modSettings = new Force_ModSettings();
        }

        public int GetOffsetMultiplier()
        {
            offsetMultiplier = Force_ModSettings.usePsycastStat
                ? (int)(offsetMultiplier * parent.pawn.GetStatValue(StatDefOf.PsychicSensitivity))
                : (int)Force_ModSettings.offSetMultiplier;
            return offsetMultiplier;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (Force_ModSettings.forceUsageHardMode && ForceAIUtility.ShouldUseAILogic(parent.pawn))
            {
                if (!ShouldUseRepulsionNow())
                    return;
            }

            int offsetMultiplier = GetOffsetMultiplier();
            Map map = parent.pawn.Map;
            if (!target.IsValid || map == null)
                return;

            var things = ThingsInRange();
            foreach (Thing thing in things)
            {
                IntVec3 pushBackPosition = TelekinesisUtility.CalculatePushPosition(
                parent.pawn.Position,
                thing.Position,
                offsetMultiplier,
                map,
                out bool hitWall
                );

                if (thing is Pawn pawnTarget && thing != parent.pawn)
                {
                    TelekinesisUtility.LaunchPawn(
                        pawnTarget,
                        pushBackPosition,
                        parent,
                        ForceDefOf.Force_ThrownPawnRepulse,
                        parent.pawn.Map,
                        hitWall,
                        hitWall ? pushBackPosition : (IntVec3?)null
                    );
                }
                else if (thing != null)
                {

                }
            }
        }

        private bool ShouldUseRepulsionNow()
        {
            var caster = parent.pawn;
            var map = caster.Map;
            float radius = parent.def.EffectRadius;

            if (map == null) return false;

            var enemiesInRange = ForceAIUtility.GetEnemiesInRange(caster, radius).Count;

            if (enemiesInRange >= 3)
                return true;

            var enemiesNearWalls = ForceAIUtility.GetEnemiesInRange(caster, radius)
                .Count(p => ForceAIUtility.IsNearWall(p.Position, map));

            if (enemiesInRange >= 2 && enemiesNearWalls >= 2)
                return true;

            var adjacentCells = GenAdj.AdjacentCellsAround.Select(c => caster.Position + c);
            int blockedSides = adjacentCells.Count(cell =>
                !cell.Walkable(map) || cell.GetEdifice(map)?.def.passability == Traversability.Impassable);

            if (blockedSides >= 3 && enemiesInRange >= 2)
                return true;

            return false;
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            bool baseResult = base.CanApplyOn(target, dest);
            bool validResult = Valid(target);
            return baseResult && validResult;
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
            bool baseValid = base.Valid(target, showMessages);
            return baseValid;
        }

        public float GetPowerForPawn()
        {
            float sensitivity = parent.pawn.GetStatValue(StatDefOf.PsychicSensitivity);
            float power = Mathf.FloorToInt(sensitivity * 2);
            return power;
        }
    }
}