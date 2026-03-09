using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TheForce_Standalone.Lightside
{
    internal class CompAbilityEffect_ControlPain : CompAbilityEffect_GiveHediff
    {
        public new CompProperties_AbilityControlPain Props => (CompProperties_AbilityControlPain)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (target.Pawn != null)
            {
                ShowPainControlMenu(target.Pawn);
            }
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (!base.Valid(target, throwMessages))
                return false;

            if (target.Pawn == null || target.Pawn.health == null)
            {
                if (throwMessages)
                    Messages.Message("Target is not a valid pawn", target.Pawn, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            return true;
        }

        private void ShowPainControlMenu(Pawn targetPawn)
        {
            var options = new List<FloatMenuOption>();

            float currentPain = targetPawn.health.hediffSet.PainTotal;
            string painInfo = $" (Current: {currentPain:P0})";

            options.Add(new FloatMenuOption(
                "Force.ControlPain.Increase".Translate() + painInfo,
                () => ApplyPainEffect(targetPawn, increase: true)
            ));

            options.Add(new FloatMenuOption(
                "Force.ControlPain.Decrease".Translate() + painInfo,
                () => ApplyPainEffect(targetPawn, increase: false)
            ));

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ApplyPainEffect(Pawn targetPawn, bool increase)
        {
            if (Props.hediffDef == null)
            {
                Log.Error("ControlPain ability: hediffDef is null");
                return;
            }

            float targetSeverity = increase ? 1f : 0.01f;
            var existingHediff = targetPawn.health.hediffSet.GetFirstHediffOfDef(Props.hediffDef);

            if (existingHediff != null)
            {
                existingHediff.Severity = targetSeverity;

                var disappearComp = existingHediff.TryGetComp<HediffComp_Disappears>();
                if (disappearComp != null)
                {
                    disappearComp.ticksToDisappear = GetDurationSeconds(targetPawn).SecondsToTicks();
                }
            }
            else
            {
                float originalSeverity = Props.severity;
                Props.severity = targetSeverity;

                ApplyInner(targetPawn, parent.pawn);
                Props.severity = originalSeverity;
            }

            string messageKey = increase ? "Force.ControlPain.Increased" : "Force.ControlPain.Decreased";
            Messages.Message(
                messageKey.Translate(targetPawn.LabelShortCap, targetSeverity.ToString("P0")),
                targetPawn,
                increase ? MessageTypeDefOf.NegativeHealthEvent : MessageTypeDefOf.PositiveEvent,
                false
            );
        }

    }

    public class CompProperties_AbilityControlPain : CompProperties_AbilityGiveHediff
    {
        public CompProperties_AbilityControlPain()
        {
            compClass = typeof(CompAbilityEffect_ControlPain);
        }
    }
}