using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace TheForce_Standalone.HediffComps
{
    public class HediffComp_CauseMentalStateRange : HediffComp
    {
        public HediffCompProperties_CauseMentalStateRange Props => (HediffCompProperties_CauseMentalStateRange)props;

        private bool mentalStateTriggeredByThis;

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            if (mentalStateTriggeredByThis && parent.Severity > Props.maxSeverity)
            {
                TryEndMentalState();
                return;
            }

            if (parent.Severity < Props.minSeverity || parent.Severity > Props.maxSeverity || !base.Pawn.IsHashIntervalTick(60, delta))
            {
                return;
            }

            if (base.Pawn.RaceProps.Humanlike)
            {
                if (base.Pawn.mindState.mentalStateHandler.CurStateDef != Props.humanMentalState &&
                    Rand.MTBEventOccurs(Props.mtbDaysToCauseMentalState, 60000f, 60f) &&
                    base.Pawn.Awake() && base.Pawn.Spawned &&
                    base.Pawn.mindState.mentalStateHandler.TryStartMentalState(Props.humanMentalState, parent.def.LabelCap, Props.forced, forceWake: false, causedByMood: false, null, transitionSilently: true))
                {
                    mentalStateTriggeredByThis = true;
                    TriggeredMentalBreak(Props.humanMentalState);
                }
            }
            else if (base.Pawn.RaceProps.Animal &&
                     base.Pawn.mindState.mentalStateHandler.CurStateDef != Props.animalMentalState &&
                     (Props.animalMentalStateAlias == null || base.Pawn.mindState.mentalStateHandler.CurStateDef != Props.animalMentalStateAlias) &&
                     Rand.MTBEventOccurs(Props.mtbDaysToCauseMentalState, 60000f, 60f) &&
                     base.Pawn.Awake() && base.Pawn.Spawned &&
                     base.Pawn.mindState.mentalStateHandler.TryStartMentalState(Props.animalMentalState, parent.def.LabelCap, forced: false, forceWake: false, causedByMood: false, null, transitionSilently: true))
            {
                mentalStateTriggeredByThis = true;
                TriggeredMentalBreak(Props.animalMentalState);
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref mentalStateTriggeredByThis, "mentalStateTriggeredByThis", false);
        }

        private void TryEndMentalState()
        {
            if (base.Pawn?.mindState?.mentalStateHandler?.CurStateDef != null)
            {
                bool shouldEnd = false;

                if (base.Pawn.RaceProps.Humanlike && base.Pawn.mindState.mentalStateHandler.CurStateDef == Props.humanMentalState)
                {
                    shouldEnd = true;
                }
                else if (base.Pawn.RaceProps.Animal &&
                        (base.Pawn.mindState.mentalStateHandler.CurStateDef == Props.animalMentalState ||
                         base.Pawn.mindState.mentalStateHandler.CurStateDef == Props.animalMentalStateAlias))
                {
                    shouldEnd = true;
                }

                if (shouldEnd && !base.Pawn.mindState.mentalStateHandler.CurState.causedByMood)
                {
                    base.Pawn.mindState.mentalStateHandler.CurState.RecoverFromState();
                    mentalStateTriggeredByThis = false;

                    if (Props.sendLetterOnAutoEnd)
                    {
                        SendAutoEndLetter();
                    }
                }
            }
        }

        public override void CompPostPostRemoved()
        {
            if (Props.endMentalStateOnCure && mentalStateTriggeredByThis)
            {
                TryEndMentalState();
            }
        }

        private void TriggeredMentalBreak(MentalStateDef mentalStateDef)
        {
            SendTriggeredLetter(mentalStateDef);
            if (Props.removeOnTriggered)
            {
                base.Pawn.health.RemoveHediff(parent);
            }
        }

        private void SendTriggeredLetter(MentalStateDef mentalStateDef)
        {
            string text = (string.IsNullOrEmpty(Props.overrideLetterLabel) ?
                ((mentalStateDef.beginLetterLabel ?? ((string)mentalStateDef.LabelCap)).CapitalizeFirst() + ": " + base.Pawn.LabelShortCap) :
                Props.overrideLetterLabel.Formatted(base.Pawn.Named("PAWN")).Resolve());

            string text2 = (string.IsNullOrEmpty(Props.overrideLetterDesc) ?
                string.Format("{0}\n\n{1}", base.Pawn.mindState.mentalStateHandler.CurState.GetBeginLetterText(), "CausedByHediff".Translate(parent.LabelCap)) :
                Props.overrideLetterDesc.Formatted(base.Pawn.Named("PAWN")).Resolve());

            Find.LetterStack.ReceiveLetter(text, text2, Props.letterDef ?? mentalStateDef.beginLetterDef, base.Pawn);
        }

        private void SendAutoEndLetter()
        {
            if (Props.autoEndLetterLabel == null && Props.autoEndLetterDesc == null)
                return;

            string text = (string.IsNullOrEmpty(Props.autoEndLetterLabel) ?
                "MentalStateEnded".Translate() + ": " + base.Pawn.LabelShortCap :
                Props.autoEndLetterLabel.Formatted(base.Pawn.Named("PAWN")).Resolve());

            string text2 = (string.IsNullOrEmpty(Props.autoEndLetterDesc) ?
                string.Format("{0} {1}", base.Pawn.LabelCap, "MentalStateEndedSeverityDesc".Translate(parent.LabelCap)) :
                Props.autoEndLetterDesc.Formatted(base.Pawn.Named("PAWN")).Resolve());

            Find.LetterStack.ReceiveLetter(text, text2, Props.autoEndLetterDef ?? LetterDefOf.NeutralEvent, base.Pawn);
        }
    }

    public class HediffCompProperties_CauseMentalStateRange : HediffCompProperties
    {
        public MentalStateDef humanMentalState;
        public MentalStateDef animalMentalState;
        public MentalStateDef animalMentalStateAlias;
        public float mtbDaysToCauseMentalState = 0.01f;
        public bool forced;
        public bool endMentalStateOnCure = true;
        public bool removeOnTriggered;
        public float minSeverity;
        public float maxSeverity = 1f;
        public string overrideLetterLabel;
        public string overrideLetterDesc;
        public LetterDef letterDef;

        public bool sendLetterOnAutoEnd = true;
        public string autoEndLetterLabel;
        public string autoEndLetterDesc;
        public LetterDef autoEndLetterDef;

        public HediffCompProperties_CauseMentalStateRange()
        {
            compClass = typeof(HediffComp_CauseMentalStateRange);
        }
    }
}
