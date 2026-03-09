using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Apprenticeship
{
    internal class InteractionWorker_TeachApprentice_Skill : InteractionWorker
    {
        private const int BaseSkillXPGain = 250;
        private const float PassionFactor = 1.5f;
        private const float InspirationChance = 0.03f;

        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            if (!IsValidMasterApprenticePair(initiator, recipient))
                return 0f;

            var initiatorComp = initiator.GetComp<CompClass_ForceUser>();
            var recipientComp = recipient.GetComp<CompClass_ForceUser>();

            if (initiatorComp == null || recipientComp == null)
                return 0f;

            int forceLevelDifference = initiatorComp.forceLevel - recipientComp.forceLevel;

            // Lower base chance than Force teaching since skill teaching is more common
            return Mathf.Clamp(0.08f * forceLevelDifference, 0.03f, 0.5f);
        }

        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks,
            out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            base.Interacted(initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets);

            var initiatorComp = initiator.GetComp<CompClass_ForceUser>();
            var recipientComp = recipient.GetComp<CompClass_ForceUser>();

            if (initiatorComp == null || recipientComp == null)
            {
                letterLabel = "Force.SkillTeaching_FailedTitle".Translate();
                letterText = "Force.SkillTeaching_FailedText".Translate(initiator.LabelShort, recipient.LabelShort);
                letterDef = LetterDefOf.NegativeEvent;
                lookTargets = new LookTargets(initiator, recipient);
                return;
            }

            // Determine which skill to teach based on master's highest skills
            SkillDef taughtSkill = DetermineSkillToTeach(initiator, recipient);

            if (taughtSkill == null)
            {
                letterLabel = "Force.SkillTeaching_FailedTitle".Translate();
                letterText = "Force.SkillTeaching_NoSkillText".Translate(initiator.LabelShort, recipient.LabelShort);
                letterDef = LetterDefOf.NegativeEvent;
                lookTargets = new LookTargets(initiator, recipient);
                return;
            }
            var masterSkill = initiator.skills.GetSkill(taughtSkill);
            var apprenticeSkill = recipient.skills.GetSkill(taughtSkill);
            int skillLevelDifference = masterSkill.Level - apprenticeSkill.Level;
            float xpMultiplier = 1f;
            if (apprenticeSkill != null)
            {
                if (apprenticeSkill.passion == Passion.Major)
                    xpMultiplier = 2f;
                else if (apprenticeSkill.passion == Passion.Minor)
                    xpMultiplier = PassionFactor;
            }

            int xpGain = Mathf.RoundToInt(BaseSkillXPGain * skillLevelDifference * xpMultiplier);

            recipient.skills.Learn(taughtSkill, xpGain, true);
            bool inspired = false;
            if (Rand.Chance(InspirationChance) && recipient.mindState != null && recipient.Inspiration != null)
            {
                var possibleInspirations = DefDatabase<InspirationDef>.AllDefs
                    .Where(insp => insp.Worker != null && insp.Worker.InspirationCanOccur(recipient))
                    .ToList();

                if (possibleInspirations.Any())
                {
                    var inspiration = possibleInspirations.RandomElement();
                    recipient.mindState.inspirationHandler.TryStartInspiration(inspiration);
                    inspired = true;
                }
            }

            if (inspired)
            {
                letterLabel = "Force.SkillTeaching_InspirationTitle".Translate();
                letterText = "Force.SkillTeaching_InspirationText".Translate(
                    initiator.LabelShort,
                    recipient.LabelShort,
                    taughtSkill.label,
                    xpGain
                );
                letterDef = LetterDefOf.PositiveEvent;
            }
            else
            {
                letterLabel = "Force.SkillTeaching_SessionTitle".Translate();
                letterText = "Force.SkillTeaching_SessionText".Translate(
                    initiator.LabelShort,
                    recipient.LabelShort,
                    taughtSkill.label,
                    xpGain
                );
                letterDef = LetterDefOf.PositiveEvent;
            }

            lookTargets = new LookTargets(initiator, recipient);

            // Show learning message
            Messages.Message("Force.SkillTeaching_Progress".Translate(
                recipient.LabelShort,
                taughtSkill.LabelCap,
                xpGain
            ), recipient, MessageTypeDefOf.PositiveEvent);
        }

        private SkillDef DetermineSkillToTeach(Pawn master, Pawn apprentice)
        {
            if (master.skills == null || apprentice.skills == null)
                return null;

            // Get all skills from the game
            var allSkills = DefDatabase<SkillDef>.AllDefs.ToList();

            // Filter to skills where master is capable (not disabled) and has at least level 1
            var teachableSkills = allSkills
                .Where(skillDef =>
                {
                    var masterSkill = master.skills.GetSkill(skillDef);

                    // Check if master is capable of this skill (not disabled by backstory/traits)
                    if (masterSkill == null || masterSkill.TotallyDisabled)
                        return false;

                    var apprenticeSkill = apprentice.skills.GetSkill(skillDef);
                    if (apprenticeSkill == null || apprenticeSkill.TotallyDisabled)
                        return false;

                    // Master should have at least level 3 and be at least 2 levels higher than apprentice
                    return masterSkill.Level >= 3 &&
                           (masterSkill.Level - apprenticeSkill.Level) >= 2;
                })
                .ToList();

            if (!teachableSkills.Any())
                return null;

            // Weight by master's skill level (higher skills more likely to be taught)
            return teachableSkills.RandomElementByWeight(skillDef =>
                master.skills.GetSkill(skillDef).Level);
        }

        private bool IsValidMasterApprenticePair(Pawn initiator, Pawn recipient)
        {
            var initiatorComp = initiator.GetComp<CompClass_ForceUser>();
            var recipientComp = recipient.GetComp<CompClass_ForceUser>();

            if (initiatorComp?.Apprenticeship == null || recipientComp?.Apprenticeship == null)
                return false;

            // Check if initiator is master of recipient
            return initiatorComp.Apprenticeship.apprentices.Contains(recipient) &&
                   recipientComp.Apprenticeship.master == initiator;
        }
    }
}