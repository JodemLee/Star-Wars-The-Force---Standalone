using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Utilities
{
    public static class ForceAIUtility
    {
        public static bool ShouldUseAILogic(Pawn caster)
        {
            if (caster == null) return false;
            return !Find.Selector.IsSelected(caster);
        }

        public static List<Pawn> GetEnemiesInRange(Pawn caster, float range)
        {
            if (caster?.Map == null || caster.Faction == null)
                return new List<Pawn>();

            return caster.Map.mapPawns.AllPawnsSpawned
                .Where(p => p != caster &&
                           !p.Dead &&
                           !p.Downed &&
                           p.Faction != null &&
                           caster.Faction.HostileTo(p.Faction) &&
                           p.Position.DistanceTo(caster.Position) <= range)
                .ToList();
        }

        public static List<Thing> GetWeaponsInRange(Pawn caster, float range)
        {
            if (caster?.Map == null || caster.Faction == null)
                return new List<Thing>();

            return caster.Map.listerThings.AllThings
                .Where(t => t.def.equipmentType == EquipmentType.Primary &&
                           t.Position.DistanceTo(caster.Position) <= range &&
                           !t.IsForbidden(caster.Faction) &&
                           t.Spawned &&
                           !t.Destroyed)
                .ToList();
        }

        public static bool IsInCover(IntVec3 pos, Map map)
        {
            if (map == null) return false;

            var thingList = map.thingGrid.ThingsListAt(pos);
            foreach (var thing in thingList)
            {
                if (thing.def.fillPercent >= 0.5f && thing.def.passability != Traversability.Standable)
                    return true;
            }
            return false;
        }

        public static bool IsNearWall(IntVec3 pos, Map map)
        {
            if (map == null) return false;

            foreach (var dir in GenAdj.CardinalDirections)
            {
                var cell = pos + dir;
                if (cell.InBounds(map) && cell.GetEdifice(map) is Building building && building.def.passability == Traversability.Impassable)
                    return true;
            }
            return false;
        }

        public static bool IsMeleeUser(Pawn pawn)
        {
            if (pawn?.equipment?.Primary == null)
                return true;

            var primary = pawn.equipment.Primary;
            var verb = pawn.TryGetAttackVerb(primary, false);
            if (verb == null) return true;

            return verb.verbProps.range <= 1.5f;
        }

        public static bool HasRangedWeapon(Pawn pawn)
        {
            if (pawn?.equipment?.Primary == null)
                return false;

            var primary = pawn.equipment.Primary;
            var verb = pawn.TryGetAttackVerb(primary, false);
            if (verb == null) return false;

            return verb.verbProps.range > 1.5f;
        }

        public static Pawn FindEnemyNearWalls(Pawn caster, float range)
        {
            var enemies = GetEnemiesInRange(caster, range);
            var map = caster.Map;

            return enemies
                .Where(p => IsNearWall(p.Position, map))
                .OrderBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindEnemyInCover(Pawn caster, float range)
        {
            var enemies = GetEnemiesInRange(caster, range);
            var map = caster.Map;

            return enemies
                .Where(p => IsInCover(p.Position, map))
                .OrderBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindMeleeThreat(Pawn caster, float range)
        {
            var enemies = GetEnemiesInRange(caster, range);

            return enemies
                .Where(p => IsMeleeThreat(p))
                .OrderBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindNearestEnemy(Pawn caster, float range)
        {
            var enemies = GetEnemiesInRange(caster, range);
            return enemies
                .OrderBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindSkilledShooter(Pawn caster, float range, int minSkill = 10)
        {
            var enemies = GetEnemiesInRange(caster, range);

            return enemies
                .Where(p => (p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0) >= minSkill)
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0)
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindSkilledMelee(Pawn caster, float range, int minSkill = 10)
        {
            var enemies = GetEnemiesInRange(caster, range);

            return enemies
                .Where(p => (p.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0) >= minSkill)
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0)
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindWoundedEnemy(Pawn caster, float range, float maxHealthPercent = 0.5f)
        {
            var enemies = GetEnemiesInRange(caster, range);

            return enemies
                .Where(p => p.health.summaryHealth.SummaryHealthPercent < maxHealthPercent)
                .OrderBy(p => p.health.summaryHealth.SummaryHealthPercent)
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindEnemyWithValuableEquipment(Pawn caster, float range, float minValue = 500f)
        {
            var enemies = GetEnemiesInRange(caster, range);

            return enemies
                .Where(p => p.equipment?.Primary?.MarketValue > minValue)
                .OrderByDescending(p => p.equipment.Primary.MarketValue)
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindEnemyNotInCover(Pawn caster, float range)
        {
            var enemies = GetEnemiesInRange(caster, range);
            var map = caster.Map;

            return enemies
                .Where(p => !IsInCover(p.Position, map))
                .OrderBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static List<EnemyCluster> FindEnemyClusters(Pawn caster, float range, int minClusterSize = 2)
        {
            var enemies = GetEnemiesInRange(caster, range);
            var clusters = new List<EnemyCluster>();
            var visited = new HashSet<Pawn>();

            foreach (var enemy in enemies)
            {
                if (visited.Contains(enemy)) continue;

                var cluster = new List<Pawn> { enemy };
                visited.Add(enemy);

                var toCheck = new Queue<Pawn>();
                toCheck.Enqueue(enemy);

                while (toCheck.Count > 0)
                {
                    var current = toCheck.Dequeue();

                    var nearbyEnemies = enemies
                        .Where(e => !visited.Contains(e) && e.Position.DistanceTo(current.Position) <= 3f);

                    foreach (var nearby in nearbyEnemies)
                    {
                        cluster.Add(nearby);
                        visited.Add(nearby);
                        toCheck.Enqueue(nearby);
                    }
                }

                if (cluster.Count >= minClusterSize)
                {
                    var centerX = (int)cluster.Average(p => p.Position.x);
                    var centerZ = (int)cluster.Average(p => p.Position.z);
                    clusters.Add(new EnemyCluster
                    {
                        enemies = cluster,
                        center = new IntVec3(centerX, 0, centerZ)
                    });
                }
            }

            return clusters;
        }

        public static IntVec3 CalculateClusterCenter(IEnumerable<Pawn> pawns)
        {
            var posList = pawns.Select(p => p.Position).ToList();
            return new IntVec3(
                (int)posList.Average(p => p.x),
                0,
                (int)posList.Average(p => p.z)
            );
        }

        public static bool IsMeleeThreat(Pawn pawn)
        {
            if (pawn.equipment == null) return false;

            var primary = pawn.equipment.Primary;
            if (primary == null) return true;

            var verb = pawn.TryGetAttackVerb(primary, false);
            if (verb == null) return false;

            return verb.verbProps.range <= 1.5f;
        }

        public static bool CanEquipWeapon(Pawn pawn)
        {
            return pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
                   pawn.health.capacities.CapableOf(PawnCapacityDefOf.Moving);
        }

        public class EnemyCluster
        {
            public List<Pawn> enemies;
            public IntVec3 center;
        }

        public static Thing FindDisassembleTarget(Pawn caster, float range)
        {
            var map = caster.Map;
            if (map == null) return null;

            // Priority 1: Enemy mechanoids (living or dead)
            var enemyMechanoids = map.mapPawns.AllPawnsSpawned
                .Where(p => p != caster &&
                           !p.Dead &&
                           p.Faction != null &&
                           caster.Faction.HostileTo(p.Faction) &&
                           IsMechanoid(p) &&
                           p.Position.DistanceTo(caster.Position) <= range)
                .OrderByDescending(p => GetMechanoidThreatValue(p))
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();

            if (enemyMechanoids != null)
                return enemyMechanoids;

            // Priority 2: Enemy buildings providing cover/defense
            var enemyBuildings = map.listerThings.AllThings
                .Where(t => t is Building building &&
                           building.Faction != null &&
                           caster.Faction.HostileTo(building.Faction) &&
                           building.def.building.IsDeconstructible &&
                           building.Position.DistanceTo(caster.Position) <= range)
                .OrderByDescending(t => GetBuildingTacticalValue(t as Building, caster))
                .ThenBy(t => t.Position.DistanceTo(caster.Position))
                .FirstOrDefault();

            if (enemyBuildings != null)
                return enemyBuildings;

            // Priority 3: Enemy equipment (weapons/armor) if caster can't equip them
            var enemyPawnsWithEquipment = GetEnemiesInRange(caster, range)
                .Where(p => p.equipment?.Primary != null &&
                           !CanEquipWeapon(caster))
                .OrderByDescending(p => p.equipment.Primary.MarketValue)
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();

            return enemyPawnsWithEquipment;
        }

        public static bool IsMechanoid(Pawn pawn)
        {
            return !pawn.RaceProps.IsFlesh;
        }

        private static float GetMechanoidThreatValue(Pawn mechanoid)
        {
            float value = 0f;

            if (mechanoid.equipment?.Primary != null)
                value += mechanoid.equipment.Primary.MarketValue * 0.1f;

            var weightClass = mechanoid.def.race.mechWeightClass?.defName;
            if (weightClass == "UltraHeavy") value += 100f;
            else if (weightClass == "Heavy") value += 75f;
            else if (weightClass == "Medium") value += 50f;
            else if (weightClass == "Light") value += 25f;

            if (mechanoid.health.summaryHealth.SummaryHealthPercent < 0.5f)
                value += 30f;

            return value;
        }

        private static float GetBuildingTacticalValue(Building building, Pawn caster)
        {
            float value = 0f;
            var map = caster.Map;
            var buildingPos = building.Position;

            var enemiesUsingCover = map.mapPawns.AllPawnsSpawned
                .Count(p => p.Faction != null &&
                           caster.Faction.HostileTo(p.Faction) &&
                           p.Position.DistanceTo(buildingPos) <= 2f &&
                           IsInCover(p.Position, map));

            value += enemiesUsingCover * 20f;

            if (!buildingPos.Walkable(map) || building.def.passability == Traversability.Impassable)
                value += 15f;

            var alliesNearBuilding = map.mapPawns.AllPawnsSpawned
                .Count(p => p.Faction == caster.Faction &&
                           p.Position.DistanceTo(buildingPos) <= 5f);

            if (alliesNearBuilding > 0)
                value += alliesNearBuilding * 10f;

            return value;
        }

        public static Pawn FindLowMoodEnemy(Pawn caster, float range, float maxMood = 0.5f)
        {
            var enemies = GetEnemiesInRange(caster, range);

            return enemies
                .Where(p => GetMoodPercentage(p) <= maxMood)
                .OrderBy(p => GetMoodPercentage(p))
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static Pawn FindDepressedEnemy(Pawn caster, float range)
        {
            return FindLowMoodEnemy(caster, range, 0.2f);
        }

        public static Pawn FindEnemyInPain(Pawn caster, float range, float minPain = 0.3f)
        {
            var enemies = GetEnemiesInRange(caster, range);

            return enemies
                .Where(p => p.health.hediffSet.PainTotal >= minPain)
                .OrderByDescending(p => p.health.hediffSet.PainTotal)
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }

        public static float GetMoodPercentage(Pawn pawn)
        {
            return pawn.needs?.mood?.CurLevelPercentage ?? 0.5f;
        }

        public static float GetPredictedEssenceGain(Pawn target)
        {
            float mood = GetMoodPercentage(target);
            return Mathf.Max(0f, 1f - mood);
        }

        public static float CalculateEssenceValue(Pawn target)
        {
            float value = 0f;

            float mood = GetMoodPercentage(target);
            value += (1f - mood) * 100f;

            value += target.health.hediffSet.PainTotal * 50f;

            var recentInjuries = target.health.hediffSet.hediffs
                .Count(h => h is Hediff_Injury && h.ageTicks < 60000); // Within 1 day
            value += recentInjuries * 20f;

            return value;
        }

        public static Thing FindBestEssenceTarget(Pawn caster, float range)
        {
            var enemies = GetEnemiesInRange(caster, range);
            if (enemies.Count == 0)
                return null;

            return enemies
                .OrderByDescending(p => CalculateEssenceValue(p))
                .ThenBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();
        }
    }
}