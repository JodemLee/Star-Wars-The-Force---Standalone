using RimWorld;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Utilities;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Telekinesis
{
    public class CompAbilityEffect_ForceThrow : CompAbilityEffect_WithDest
    {
        public float baseDamage = 1f;

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            base.AICanTargetNow(target);
            return Force_ModSettings.forceUsageHardMode;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (parent.pawn == null || parent.pawn.Map == null)
                return;

            if (ForceAIUtility.ShouldUseAILogic(parent.pawn))
            {
                target = GetAITarget();
                dest = GetThrowDestination(target);
            }

            var projectileDef = DefDatabase<ThingDef>.GetNamed("Force_ThrowItem");
            if (projectileDef == null)
                return;

            int damageAmount = projectileDef.projectile?.GetDamageAmount(baseDamage, null, null) ?? 0;

            if (!target.IsValid || target.Thing == null)
                return;

            switch (target.Thing)
            {
                case Pawn targetPawn:
                    TelekinesisUtility.LaunchThing(targetPawn, dest, dest.Cell, parent.pawn, projectileDef, damageAmount);
                    break;
                case Building building:
                    if (TelekinesisUtility.TryMinifyBuilding(building, out var minified))
                    {
                        TelekinesisUtility.LaunchThing(minified, dest, dest.Cell, parent.pawn, projectileDef, damageAmount);
                    }
                    else
                    {
                        TelekinesisUtility.LaunchThing(building, dest, dest.Cell, parent.pawn, projectileDef, damageAmount);
                    }
                    break;
                case Thing thing:
                    TelekinesisUtility.LaunchThing(thing, dest, dest.Cell, parent.pawn, projectileDef, damageAmount);
                    break;
            }
        }

        private LocalTargetInfo GetAITarget()
        {
            var caster = parent.pawn;
            var map = caster.Map;
            float range = parent.def.verbProperties.range;

            var items = FindThrowableItems(caster, range);
            if (items.Count > 0)
            {
                var bestItem = SelectWeightedItem(items);
                if (bestItem != null)
                    return new LocalTargetInfo(bestItem);
            }

            var target = ForceAIUtility.FindEnemyNearWalls(caster, range)
                      ?? ForceAIUtility.FindEnemyInCover(caster, range)
                      ?? ForceAIUtility.FindMeleeThreat(caster, range)
                      ?? ForceAIUtility.FindNearestEnemy(caster, range);

            return target != null ? new LocalTargetInfo(target) : LocalTargetInfo.Invalid;
        }

        private List<Thing> FindThrowableItems(Pawn caster, float range)
        {
            var casterPos = caster.Position;
            var map = caster.Map;

            return map.listerThings.AllThings
                .Where(t => t.Position.DistanceTo(casterPos) <= range &&
                           t != caster &&
                           CanTargetThing(t) &&
                           !t.Destroyed &&
                           t is not Building)
                .ToList();
        }

        private bool CanTargetThing(Thing thing)
        {
            if (thing == null || thing.Destroyed) return false;

            var category = thing.def.category;
            if (category == ThingCategory.Ethereal ||
                category == ThingCategory.Mote ||
                category == ThingCategory.Filth)
                return false;

            return thing.def.BaseMass <= 1000f;
        }

        private Thing SelectWeightedItem(List<Thing> items)
        {
            var weightedList = new List<(Thing thing, float weight)>();

            foreach (var item in items)
            {
                float weight = CalculateItemWeight(item);
                if (weight > 0)
                {
                    weightedList.Add((item, weight));
                }
            }

            if (weightedList.Count == 0) return null;

            float totalWeight = weightedList.Sum(x => x.weight);
            var randomValue = Rand.Value * totalWeight;

            float currentSum = 0;
            foreach (var (thing, weight) in weightedList)
            {
                currentSum += weight;
                if (randomValue <= currentSum)
                    return thing;
            }

            return weightedList.Last().thing;
        }

        private float CalculateItemWeight(Thing thing)
        {
            float weight = 1000f;

            if (thing is Pawn pawn)
            {
                weight *= 0.5f;
                if (pawn.Faction != null && parent.pawn.Faction != null &&
                    !pawn.Faction.HostileTo(parent.pawn.Faction))
                {
                    weight *= 0.1f;
                }
            }

            if (thing.MarketValue > 100)
                weight *= 1.5f;

            if (thing.def.BaseMass > 50)
                weight *= 1.2f;

            if (thing.def.BaseMass < 5)
                weight *= 0.8f;

            return Mathf.Clamp(weight, 1f, 1000f);
        }

        private LocalTargetInfo GetThrowDestination(LocalTargetInfo target)
        {
            var caster = parent.pawn;
            var map = caster.Map;
            float range = parent.def.verbProperties.range;

            var casterPos = caster.Position;
            var targetPos = target.Cell;

            var enemyPawns = ForceAIUtility.GetEnemiesInRange(caster, range)
                .Where(p => p != target.Thing)
                .ToList();

            if (enemyPawns.Count > 0)
            {
                var enemy = enemyPawns.RandomElement();
                return new LocalTargetInfo(enemy);
            }

            var potentialCells = new List<IntVec3>();
            int searchRadius = Mathf.Min((int)range, 15);

            for (int x = -searchRadius; x <= searchRadius; x++)
            {
                for (int z = -searchRadius; z <= searchRadius; z++)
                {
                    var cell = targetPos + new IntVec3(x, 0, z);
                    if (cell.InBounds(map) &&
                        cell.DistanceTo(targetPos) >= 6 &&
                        cell.DistanceTo(casterPos) <= range &&
                        GenSight.LineOfSight(targetPos, cell, map, skipFirstCell: true))
                    {
                        if (cell.Walkable(map) || map.thingGrid.ThingsAt(cell).Any())
                        {
                            potentialCells.Add(cell);
                        }
                    }
                }
            }

            if (potentialCells.Count > 0)
            {
                potentialCells.Sort((a, b) => b.DistanceTo(targetPos).CompareTo(a.DistanceTo(targetPos)));
                int count = Mathf.Max(1, potentialCells.Count / 4);
                var selectedCell = potentialCells.Take(count).RandomElement();
                return new LocalTargetInfo(selectedCell);
            }

            for (int i = 0; i < 20; i++)
            {
                float angle = Rand.Range(0f, 360f);
                float distance = Rand.Range(6, range);

                var offset = new IntVec3(
                    (int)(Mathf.Cos(angle * Mathf.Deg2Rad) * distance),
                    0,
                    (int)(Mathf.Sin(angle * Mathf.Deg2Rad) * distance)
                );

                var cell = targetPos + offset;

                if (cell.InBounds(map) && cell.DistanceTo(targetPos) >= 6)
                {
                    return new LocalTargetInfo(cell);
                }
            }

            return new LocalTargetInfo(caster.Position);
        }

        public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
        {
            if (ForceAIUtility.ShouldUseAILogic(parent.pawn))
            {
                return true;
            }

            if (parent?.pawn == null)
            {
                return false;
            }

            if (!base.ValidateTarget(target, showMessages))
            {
                return false;
            }

            if (!selectedTarget.IsValid)
            {
                if (target.Thing is Building building)
                {
                    if (!building.def.Minifiable)
                    {
                        if (showMessages)
                            Messages.Message("Force.Throw_NonMinifiableBuilding".Translate(),
                                parent.pawn,
                                MessageTypeDefOf.RejectInput);
                        return false;
                    }
                }
            }

            return true;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref baseDamage, "baseDamage", 1f);
        }
    }

    public class CompProperties_ForceThrow : CompProperties_EffectWithDest
    {
        public float baseDamage = 1f;

        public CompProperties_ForceThrow()
        {
            compClass = typeof(CompAbilityEffect_ForceThrow);
            destination = AbilityEffectDestination.Selected;
        }
    }
}