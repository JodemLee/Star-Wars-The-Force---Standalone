using RimWorld;
using Verse;

namespace TheForce_Standalone
{
    public class StatWorker_ForceAttunement : StatWorker
    {
        public override float GetBaseValueFor(StatRequest request)
        {
            if (!request.HasThing || !(request.Thing is Pawn pawn))
                return base.GetBaseValueFor(request);

            var forceComp = pawn.TryGetComp<CompClass_ForceUser>();
            if (forceComp == null)
                return base.GetBaseValueFor(request);

            if (stat == ForceDefOf.Force_Darkside_Attunement)
                return forceComp.Alignment.darkSideAttunement;
            else if (stat == ForceDefOf.Force_Lightside_Attunement)
                return forceComp.Alignment.lightSideAttunement;

            return base.GetBaseValueFor(request);
        }

        public override string GetExplanationUnfinalized(StatRequest req, ToStringNumberSense numberSense)
        {
            return base.GetExplanationUnfinalized(req, numberSense);
        }
    }
}