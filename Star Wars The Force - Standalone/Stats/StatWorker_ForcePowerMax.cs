using RimWorld;
using Verse;

namespace TheForce_Standalone
{
    public class StatWorker_ForcePowerMax : StatWorker
    {
        public override float GetValueUnfinalized(StatRequest req, bool applyPostProcess = true)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn))
                return base.GetValueUnfinalized(req, applyPostProcess);

            float baseValue = stat.defaultBaseValue;
            float forceLevel = pawn.GetStatValue(ForceDefOf.Force_Level, true);
            float psychicSensitivity = pawn.GetStatValue(StatDefOf.PsychicSensitivity, true);
            return (baseValue + (forceLevel * 5f)) * (psychicSensitivity <= 0 ? 1f : psychicSensitivity);
        }

        public override string GetExplanationUnfinalized(StatRequest req, ToStringNumberSense numberSense)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn))
                return base.GetExplanationUnfinalized(req, numberSense);

            float baseValue = stat.defaultBaseValue;
            float forceLevel = pawn.GetStatValue(ForceDefOf.Force_Level, true);
            float psychicSensitivity = pawn.GetStatValue(StatDefOf.PsychicSensitivity, true);
            float totalValue = (baseValue + (forceLevel * 5f)) * (psychicSensitivity <= 0 ? 1f : psychicSensitivity);

            return "Force_StatExplanation".Translate(
                totalValue.ToString("F1"),
                baseValue.ToString("F1"),
                forceLevel.ToString("F1"),
                (forceLevel * 5f).ToString("F1"),
                psychicSensitivity.ToString("F2")
            );
        }
    }
}