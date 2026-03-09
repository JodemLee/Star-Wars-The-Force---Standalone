using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Generic;
using TheForce_Standalone.Lightside;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Lightside
{
    internal class CompAbilityEffect_ControlDisease : CompAbilityEffect
    {
        public new CompProperties_AbilityControlDisease Props => (CompProperties_AbilityControlDisease)props;

        private Hediff selectedDisease;
        private bool increaseMode;

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (!base.Valid(target, throwMessages))
                return false;

            if (target.Pawn == null || target.Pawn.health == null || target.Pawn.health.immunity == null)
            {
                return false;
            }

            // Check if there are any immunizable diseases
            if (target.Pawn.health.hediffSet.hediffs
                .Any(hediff => hediff.def.CompProps<HediffCompProperties_Immunizable>() != null))
            {
                return true;
            }

            if (throwMessages)
            {
                Messages.Message("No immunizable diseases found", target.Pawn, MessageTypeDefOf.RejectInput, false);
            }

            return false;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            if (target.Pawn != null)
            {
                // Clear any previously selected disease
                selectedDisease = null;

                // Show the first menu to select the disease
                ShowDiseaseSelectionMenu(target);
            }
        }

        private void ShowDiseaseSelectionMenu(LocalTargetInfo target)
        {
            var pawn = target.Pawn;
            var options = new List<FloatMenuOption>();

            // Get all immunizable diseases the pawn has
            var diseases = pawn.health.hediffSet.hediffs
                .Where(hediff => hediff.def.CompProps<HediffCompProperties_Immunizable>() != null)
                .ToList();

            foreach (var disease in diseases)
            {
                var diseaseCopy = disease; // Prevent closure issues
                string label = disease.def.LabelCap;

                // Get current immunity level
                var immunityRecord = pawn.health.immunity.GetImmunityRecord(disease.def);
                float currentImmunity = immunityRecord?.immunity ?? 0f;

                // Format tooltip with current immunity
                string tooltip = $"Current immunity: {currentImmunity:P0}\n{disease.def.description}";

                var option = new FloatMenuOption(label, () =>
                {
                    selectedDisease = diseaseCopy;
                    ShowDirectionMenu(target);
                })
                {
                    tooltip = tooltip
                };

                options.Add(option);
            }

            if (options.Any())
            {
                Find.WindowStack.Add(new FloatMenu(options));
            }
            else
            {
                Messages.Message("No diseases found to control", target.Pawn, MessageTypeDefOf.RejectInput, false);
            }
        }

        private void ShowDirectionMenu(LocalTargetInfo target)
        {
            var options = new List<FloatMenuOption>();

            options.Add(new FloatMenuOption("Force.ControlDisease.Increase".Translate(), () =>
            {
                increaseMode = true;
                ShowFPSelectionMenu(target);
            }));

            options.Add(new FloatMenuOption("Force.ControlDisease.Decrease".Translate(), () =>
            {
                increaseMode = false;
                ShowFPSelectionMenu(target);
            }));

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ShowFPSelectionMenu(LocalTargetInfo target)
        {
            var pawn = parent.pawn;

            Action<LocalTargetInfo, float> immunityAction = (tgt, percentage) =>
            {
                if (selectedDisease != null && tgt.Pawn != null)
                {
                    ModifyImmunity(tgt.Pawn, selectedDisease, percentage, increaseMode);
                }
            };

            Utility_FPCostMenu.ShowForcePercentageMenu(
                pawn,
                target,
                Utility_FPCostMenu.CreateDetailedPercentages(immunityAction),
                "Force.ControlDisease.NotEnoughFP".Translate()
            );
        }

        private void ModifyImmunity(Pawn targetPawn, Hediff disease, float percentage, bool increase)
        {
            var forceUser = parent.pawn.GetComp<CompClass_ForceUser>();
            if (forceUser == null) return;

            float fpCost;
            if (percentage >= 1.0f)
            {
                fpCost = forceUser.currentFP;
            }
            else
            {
                fpCost = forceUser.currentFP * percentage;
            }

            if (forceUser.currentFP < fpCost)
            {
                Messages.Message("Force.ControlDisease.NotEnoughFP".Translate(parent.pawn.LabelShort, fpCost),
                    targetPawn, MessageTypeDefOf.RejectInput, false);
                return;
            }

            var immunityHandler = targetPawn.health.immunity;
            var immunityRecord = immunityHandler.GetImmunityRecord(disease.def);

            float baseChange = Props.baseImmunityChange;
            float totalChange = baseChange * percentage;

            if (!increase)
            {
                totalChange = -totalChange;
            }

            if (immunityRecord != null)
            {
                float oldImmunity = immunityRecord.immunity;
                immunityRecord.immunity = Mathf.Clamp01(immunityRecord.immunity + totalChange);
                forceUser.currentFP -= fpCost;
                string direction = increase ? "increased" : "decreased";
                Messages.Message($"Immunity to {disease.def.LabelCap} {direction} from {oldImmunity:P0} to {immunityRecord.immunity:P0}",
                    targetPawn, MessageTypeDefOf.TaskCompletion, false);

                if (increase && immunityRecord.immunity >= 0.999f)
                {
                    targetPawn.health.RemoveHediff(disease);
                    Messages.Message($"{targetPawn.LabelShortCap} has fully recovered from {disease.def.LabelCap}",
                        targetPawn, MessageTypeDefOf.PositiveEvent, false);
                }
            }
            else if (increase)
            {
                immunityHandler.TryAddImmunityRecord(disease.def, disease.def);
                immunityRecord = immunityHandler.GetImmunityRecord(disease.def);
                if (immunityRecord != null)
                {
                    immunityRecord.immunity = Mathf.Clamp01(totalChange);

                    forceUser.currentFP -= fpCost;

                    Messages.Message($"Immunity to {disease.def.LabelCap} created at {immunityRecord.immunity:P0}",
                        targetPawn, MessageTypeDefOf.TaskCompletion, false);
                }
            }
            else
            {
                Messages.Message($"No immunity to {disease.def.LabelCap} found to decrease",
                    targetPawn, MessageTypeDefOf.RejectInput, false);
            }
        }
    }

    public class CompProperties_AbilityControlDisease : CompProperties_AbilityEffect
    {
        public float baseImmunityChange = 0.3f;
        public float range = 10f;
        public CompProperties_AbilityControlDisease()
        {
            compClass = typeof(CompAbilityEffect_ControlDisease);
        }
    }
}