using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Apprenticeship
{
    internal class FloatMenuOptionProvider_Apprenticeship : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;
        protected override bool MechanoidCanDo => false;
        protected override bool CanSelfTarget => false;
        public override bool CanTargetDespawned => false;

        public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context)
        {
            if (!base.SelectedPawnValid(pawn, context))
                return false;

            var forceUser = pawn.GetComp<CompClass_ForceUser>();
            if (forceUser?.Apprenticeship == null)
                return false;

            return forceUser.Apprenticeship.apprentices.Any();
        }

        public override bool TargetPawnValid(Pawn pawn, FloatMenuContext context)
        {
            if (!base.TargetPawnValid(pawn, context))
                return false;

            var selectedPawn = context.FirstSelectedPawn;
            var selectedForceUser = selectedPawn?.GetComp<CompClass_ForceUser>();
            var targetForceUser = pawn.GetComp<CompClass_ForceUser>();

            if (selectedForceUser?.Apprenticeship == null || targetForceUser?.Apprenticeship == null)
                return false;

            return selectedForceUser.Apprenticeship.apprentices.Contains(pawn) &&
                   targetForceUser.Apprenticeship.master == selectedPawn;
        }

        public override bool Applies(FloatMenuContext context)
        {
            if (!base.Applies(context))
                return false;

            var selectedPawn = context.FirstSelectedPawn;
            if (selectedPawn == null)
                return false;

            var forceUser = selectedPawn.GetComp<CompClass_ForceUser>();
            if (forceUser?.Apprenticeship == null)
                return false;

            return forceUser.Apprenticeship.apprentices
                .Any(a => a.Spawned && !a.Downed && !a.InMentalState);
        }

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            var selectedPawn = context.FirstSelectedPawn;

            return new FloatMenuOption(
                "Force.TeachApprentice".Translate(clickedPawn.LabelShort),
                delegate
                {
                    List<FloatMenuOption> subOptions = new List<FloatMenuOption>();
                    subOptions.Add(new FloatMenuOption(
                        "Force.DeepTeaching".Translate(),
                        delegate
                        {
                            var interaction = new InteractionWorker_TeachApprentice();
                            selectedPawn.interactions.TryInteractWith(clickedPawn, ForceDefOf.Force_DeepTeaching);
                        }
                    ));
                }
            );
        }
    }
}