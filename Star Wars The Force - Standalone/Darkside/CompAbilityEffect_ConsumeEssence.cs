using RimWorld;
using TheForce_Standalone.Utilities;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Darkside
{
    internal class CompAbilityEffect_ConsumeEssence : CompAbilityEffect
    {
        public new CompProperties_AbilityEffect_ConsumeEssence Props => (CompProperties_AbilityEffect_ConsumeEssence)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (Force_ModSettings.forceUsageHardMode && ForceAIUtility.ShouldUseAILogic(parent.pawn))
            {
                target = GetAITarget();
                if (!target.IsValid)
                    return;
            }

            Pawn caster = parent.pawn;
            Pawn targetPawn = target.Pawn;

            if (caster == null || targetPawn == null)
                return;

            float targetMood = GetTargetMood(targetPawn);
            float severityGain = 1f - targetMood;
            ApplyHediffToCaster(caster, severityGain);
        }

        private LocalTargetInfo GetAITarget()
        {
            var caster = parent.pawn;
            float range = parent.def.verbProperties.range;

            // Use utility method to find best essence target
            var bestTarget = ForceAIUtility.FindBestEssenceTarget(caster, range);
            if (bestTarget != null)
                return new LocalTargetInfo(bestTarget);

            // Fallback: find depressed enemy
            var depressed = ForceAIUtility.FindDepressedEnemy(caster, range);
            if (depressed != null)
                return new LocalTargetInfo(depressed);

            // Fallback: find enemy in pain
            var inPain = ForceAIUtility.FindEnemyInPain(caster, range, 0.3f);
            if (inPain != null)
                return new LocalTargetInfo(inPain);

            // Fallback: find low mood enemy
            var lowMood = ForceAIUtility.FindLowMoodEnemy(caster, range, 0.5f);
            if (lowMood != null)
                return new LocalTargetInfo(lowMood);

            // Last resort: nearest enemy
            var nearest = ForceAIUtility.FindNearestEnemy(caster, range);
            return nearest != null ? new LocalTargetInfo(nearest) : LocalTargetInfo.Invalid;
        }

        private float GetTargetMood(Pawn targetPawn)
        {
            if (targetPawn.needs?.mood != null)
            {
                return targetPawn.needs.mood.CurLevelPercentage;
            }
            return 0.5f;
        }

        private void ApplyHediffToCaster(Pawn caster, float severityGain)
        {
            if (Props.hediffDef == null || severityGain <= 0f)
                return;

            Hediff hediff = caster.health.hediffSet.GetFirstHediffOfDef(Props.hediffDef);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(Props.hediffDef, caster);
                hediff.Severity = severityGain;
                caster.health.AddHediff(hediff);
            }
            else
            {
                hediff.Severity += severityGain;
            }
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (!base.Valid(target, throwMessages))
                return false;

            Pawn targetPawn = target.Pawn;
            if (targetPawn == null)
            {
                if (throwMessages)
                    Messages.Message("MustTargetPawn".Translate(), parent.pawn, MessageTypeDefOf.RejectInput);
                return false;
            }

            return true;
        }

        public override string ExtraLabelMouseAttachment(LocalTargetInfo target)
        {
            Pawn targetPawn = target.Pawn;
            if (targetPawn == null || Props.hediffDef == null)
                return null;

            float targetMood = GetTargetMood(targetPawn);
            float predictedGain = 1f - targetMood;

            if (predictedGain > 0f)
            {
                return "Gain".Translate() + ": " + Props.hediffDef.label + " +" + predictedGain.ToString("F2");
            }

            return null;
        }
    }

    public class CompProperties_AbilityEffect_ConsumeEssence : CompProperties_AbilityEffect
    {
        public HediffDef hediffDef;

        public CompProperties_AbilityEffect_ConsumeEssence()
        {
            compClass = typeof(CompAbilityEffect_ConsumeEssence);
        }
    }
}