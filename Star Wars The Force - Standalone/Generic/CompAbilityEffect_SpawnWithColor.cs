using RimWorld;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Generic
{
    internal class CompAbilityEffect_SpawnWithColor : CompAbilityEffect
    {
        public new CompProperties_AbilitySpawnWithColor Props => (CompProperties_AbilitySpawnWithColor)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            Thing spawnedThing = GenSpawn.Spawn(Props.thingDef, target.Cell, parent.pawn.Map);

            Color colorToUse = Props.color;
            if (colorToUse == default && parent.pawn != null)
            {
                var forceComp = parent.pawn.GetComp<CompClass_ForceUser>();
                if (forceComp != null && ForceSensitivityUtils.IsValidForceUser(parent.pawn))
                {
                    colorToUse = forceComp.barColor;
                }
            }

            if (colorToUse != default && spawnedThing is ThingWithComps thingWithComps)
            {
                CompColorable colorable = thingWithComps.GetComp<CompColorable>();
                if (colorable != null)
                {
                    colorable.SetColor(colorToUse);
                }
            }

            if (Props.sendSkipSignal)
            {
                CompAbilityEffect_Teleport.SendSkipUsedSignal(target, parent.pawn);
            }
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (target.Cell.Filled(parent.pawn.Map) || (!Props.allowOnBuildings && target.Cell.GetEdifice(parent.pawn.Map) != null))
            {
                if (throwMessages)
                {
                    Messages.Message("CannotUseAbility".Translate(parent.def.label) + ": " + "AbilityOccupiedCells".Translate(), target.ToTargetInfo(parent.pawn.Map), MessageTypeDefOf.RejectInput, historical: false);
                }
                return false;
            }
            return true;
        }
    }

    public class CompProperties_AbilitySpawnWithColor : CompProperties_AbilityEffect
    {
        public ThingDef thingDef;
        public bool allowOnBuildings = true;
        public bool sendSkipSignal = true;
        public Color color;

        public CompProperties_AbilitySpawnWithColor()
        {
            compClass = typeof(CompAbilityEffect_SpawnWithColor);
        }
    }
}