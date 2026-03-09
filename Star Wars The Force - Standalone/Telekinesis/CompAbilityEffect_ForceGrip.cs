using RimWorld;
using TheForce_Standalone.HediffComps;
using Verse;
using TheForce_Standalone.Utilities;
using System.Linq;

namespace TheForce_Standalone.Telekinesis
{
    internal class CompAbilityEffect_ForceGrip : CompAbilityEffect
    {
        public new CompProperties_AbilityForceGrip Props => (CompProperties_AbilityForceGrip)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (Force_ModSettings.forceUsageHardMode && ForceAIUtility.ShouldUseAILogic(parent.pawn))
            {
                target = GetAITarget();
            }

            if (target.Thing == null || !target.Thing.Spawned) return;

            var hediff = parent.pawn.health.hediffSet.GetFirstHediffOfDef(Props.holdingHediff);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(Props.holdingHediff, parent.pawn);
                parent.pawn.health.AddHediff(hediff);
            }

            if (hediff.TryGetComp<HediffComp_ThingHolder>() is HediffComp_ThingHolder holder)
            {
                if (holder.HeldThing != null)
                {
                    holder.TryReleaseThing(out _);
                }
                target.Thing.DeSpawn(DestroyMode.Vanish);
                holder.TryStoreThing(target.Thing);
            }
        }

        private LocalTargetInfo GetAITarget()
        {
            var caster = parent.pawn;
            float range = parent.def.verbProperties.range;
            var map = caster.Map;

            var enemies = ForceAIUtility.GetEnemiesInRange(caster, range);

            var isolated = enemies
                .Where(p => IsIsolated(p, map, 5))
                .OrderBy(p => p.Position.DistanceTo(caster.Position))
                .FirstOrDefault();

            if (isolated != null)
                return new LocalTargetInfo(isolated);

            var skilled = ForceAIUtility.FindSkilledShooter(caster, range, 12)
                       ?? ForceAIUtility.FindSkilledMelee(caster, range, 12)
                       ?? ForceAIUtility.FindEnemyWithValuableEquipment(caster, range, 500)
                       ?? ForceAIUtility.FindWoundedEnemy(caster, range, 0.3f)
                       ?? ForceAIUtility.FindNearestEnemy(caster, range);

            return skilled != null ? new LocalTargetInfo(skilled) : LocalTargetInfo.Invalid;
        }

        private bool IsIsolated(Pawn pawn, Map map, float isolationRadius)
        {
            var allies = map.mapPawns.AllPawnsSpawned
                .Where(p => p != pawn && p.Faction == pawn.Faction && !p.Dead && !p.Downed)
                .ToList();

            return allies.Count == 0 ||
                   allies.All(p => p.Position.DistanceTo(pawn.Position) > isolationRadius);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            return base.Valid(target, throwMessages);
        }
    }

    internal class CompProperties_AbilityForceGrip : CompProperties_AbilityEffect
    {
        public HediffDef holdingHediff;
        public CompProperties_AbilityForceGrip()
        {
            compClass = typeof(CompAbilityEffect_ForceGrip);
        }
    }
}