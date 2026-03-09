using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Mod_Extensions;
using Verse;

namespace TheForce_Standalone.Misc
{
    public class FloatMenuOptionProvider_RemoveHediff : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;

        public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context)
        {
            if (!base.SelectedPawnValid(pawn, context))
                return false;

            if (!pawn.IsColonistPlayerControlled)
                return false;

            return true;
        }

        public override bool TargetPawnValid(Pawn targetPawn, FloatMenuContext context)
        {
            if (!base.TargetPawnValid(targetPawn, context))
                return false;

            return targetPawn.health.hediffSet.hediffs.Any(hediff =>
                hediff.def.HasModExtension<ModExtension_Removable>());
        }

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            Hediff snapHediff = clickedPawn.health.hediffSet.hediffs.FirstOrDefault(h =>
                h.def.HasModExtension<ModExtension_Removable>());

            if (snapHediff == null)
                return null;

            return new FloatMenuOption(
                "Force_RemoveHediffFloat".Translate(snapHediff.Label),
                () => RemoveHediffAction(context.FirstSelectedPawn, clickedPawn),
                MenuOptionPriority.Default
            );
        }

        private void RemoveHediffAction(Pawn doctor, Pawn patient)
        {
            List<Hediff> hediffsToRemove = patient.health.hediffSet.hediffs
                .Where(h => h.def.HasModExtension<ModExtension_Removable>())
                .ToList();

            if (hediffsToRemove.Count > 0)
            {
                foreach (Hediff hediff in hediffsToRemove)
                {
                    patient.health.RemoveHediff(hediff);
                }
            }
        }
    }
}