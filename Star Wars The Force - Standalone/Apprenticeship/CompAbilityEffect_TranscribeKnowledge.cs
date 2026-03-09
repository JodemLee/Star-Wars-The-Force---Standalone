using RimWorld;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Dialogs;
using TheForce_Standalone.Generic;
using Verse;

namespace TheForce_Standalone.Apprenticeship
{
    internal class CompAbilityEffect_TranscribeKnowledge : CompAbilityEffect
    {
        private ThingDef JediHolocron => DefDatabase<ThingDef>.GetNamedSilentFail("Force_JediHolocron");
        private ThingDef SithHolocron => DefDatabase<ThingDef>.GetNamedSilentFail("Force_SithHolocron");

        public new CompProperties_AbilityTranscribeKnowledge Props => (CompProperties_AbilityTranscribeKnowledge)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            // Get caster's abilities
            var abilities = GetCasterTranscribableAbilities(parent.pawn);

            if (!abilities.Any())
            {
                Messages.Message("Force.NoAbilitiesToTranscribe".Translate(), parent.pawn, MessageTypeDefOf.RejectInput);
                return;
            }

            Find.WindowStack.Add(new Dialog_SelectAbilityForTranscribe(parent.pawn, abilities, (ability) =>
            {
                SpawnHolocronWithAbility(ability, target.Cell);
            }));
        }

        private void SpawnHolocronWithAbility(AbilityDef ability, IntVec3 targetCell)
        {
            if (ability == null)
            {
                Log.Error("TranscribeKnowledge: No ability selected!");
                return;
            }

            ThingDef holocronToSpawn = GetHolocronBasedOnAlignment();

            if (holocronToSpawn == null)
            {
                Log.Error($"TranscribeKnowledge: Could not find holocron defs!");
                return;
            }

            Thing holocron = GenSpawn.Spawn(holocronToSpawn, targetCell, parent.pawn.Map);

            var holocronComp = holocron.TryGetComp<CompUseEffect_GainRandomAbility>();
            if (holocronComp != null)
            {
                holocronComp.SetStoredAbility(ability);

                string newLabel = $"{holocron.Label} ({ability.LabelCap})";
                holocron.def.label = newLabel;

                Messages.Message("Force.HolocronCreated".Translate(ability.LabelCap,
                    holocronToSpawn.label), holocron, MessageTypeDefOf.PositiveEvent);
            }
        }

        private ThingDef GetHolocronBasedOnAlignment()
        {
            var forceUserComp = parent.pawn.GetComp<CompClass_ForceUser>();
            if (forceUserComp == null) return JediHolocron;

            if (forceUserComp.Alignment.LightSideAttunement > forceUserComp.Alignment.DarkSideAttunement)
                return JediHolocron;
            else
                return SithHolocron;
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            // Check if cell is valid
            if (target.Cell.Filled(parent.pawn.Map) || target.Cell.GetEdifice(parent.pawn.Map) != null)
            {
                if (throwMessages)
                {
                    Messages.Message("CannotUseAbility".Translate(parent.def.label) + ": " +
                        "AbilityOccupiedCells".Translate(), target.ToTargetInfo(parent.pawn.Map),
                        MessageTypeDefOf.RejectInput);
                }
                return false;
            }

            // Check if pawn has any abilities to transcribe
            var casterAbilities = GetCasterTranscribableAbilities(parent.pawn);
            if (!casterAbilities.Any())
            {
                if (throwMessages)
                {
                    Messages.Message("Force.NoAbilitiesToTranscribe".Translate(),
                        parent.pawn, MessageTypeDefOf.RejectInput);
                }
                return false;
            }

            return true;
        }

        private List<AbilityDef> GetCasterTranscribableAbilities(Pawn pawn)
        {
            var forceUserComp = pawn.GetComp<CompClass_ForceUser>();
            if (forceUserComp == null) return new List<AbilityDef>();

            // Get all abilities the caster knows
            return forceUserComp.unlockedAbiliities
                .Select(defName => DefDatabase<AbilityDef>.GetNamedSilentFail(defName))
                .Where(ability => ability != null)
                .Where(ability => ability.HasModExtension<ForceAbilityDefExtension>()) // Only Force abilities
                .ToList();
        }
    }


    public class CompProperties_AbilityTranscribeKnowledge : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityTranscribeKnowledge()
        {
            compClass = typeof(CompAbilityEffect_TranscribeKnowledge);
        }

    }
}
