using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using Verse;
using Verse.Grammar;

namespace TheForce_Standalone.Misc
{
    public class GameCondition_LightsideNexus : GameCondition
    {
        public PsychicDroneLevel level = PsychicDroneLevel.GoodMedium;

        public override string Label => def.label;

        public override string LetterText => def.letterText;

        public override void RandomizeSettings(float points, Map map, List<Rule> outExtraDescriptionRules, Dictionary<string, string> outExtraDescriptionConstants)
        {
            level = PsychicDroneLevel.GoodMedium;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref level, "level", PsychicDroneLevel.None);
        }
    }

    public class GameCondition_DarksideNexus : GameCondition
    {
        public override string LetterText => def.letterText;

        public override string Description => base.Description;

        public override void Init()
        {
            base.Init();
        }

        public override void ExposeData()
        {
            base.ExposeData();
        }

        public void CheckPawn(Pawn pawn)
        {
            if (pawn.RaceProps.Humanlike && !pawn.health.hediffSet.HasHediff(HediffDefOf.PsychicSuppression))
            {
                pawn.health.AddHediff(HediffDefOf.PsychicSuppression);
            }
        }

        public override void GameConditionTick()
        {
            foreach (Map affectedMap in base.AffectedMaps)
            {
                List<Pawn> allPawns = affectedMap.mapPawns.AllPawns;
                for (int i = 0; i < allPawns.Count; i++)
                {
                    CheckPawn(allPawns[i]);
                }
            }
        }

        public override void RandomizeSettings(float points, Map map, List<Rule> outExtraDescriptionRules, Dictionary<string, string> outExtraDescriptionConstants)
        {
            base.RandomizeSettings(points, map, outExtraDescriptionRules, outExtraDescriptionConstants);
        }
    }


    public class ThoughtWorker_ForceNexus : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            // Check if pawn is on a map (not in caravan)
            Map mapHeld = p.MapHeld;
            if (mapHeld != null)
            {
                var lightside = mapHeld.gameConditionManager.GetActiveCondition<GameCondition_LightsideNexus>();
                if (lightside != null)
                {
                    return ThoughtState.ActiveAtStage(0);
                }

                var darkside = mapHeld.gameConditionManager.GetActiveCondition<GameCondition_DarksideNexus>();
                if (darkside != null)
                {
                    float severity = p.GetStatValue(StatDefOf.PsychicSensitivity);
                    if (severity < 0.5f)
                        return ThoughtState.ActiveAtStage(1);
                    else if (severity < 1.0f)
                        return ThoughtState.ActiveAtStage(2);
                    else if (severity < 1.5f)
                        return ThoughtState.ActiveAtStage(3);
                    else
                        return ThoughtState.ActiveAtStage(4);
                }
            }

            return ThoughtState.Inactive;
        }
    }
    public class ForceNexusExtension : DefModExtension
    {
        public string lightsideDef = "LightsideNexusPresence";
        public string darksideDef = "DarksideNexusPresence";
    }
}

