using RimWorld;
using System.Linq;
using Verse;

namespace TheForce_Standalone.Generic
{
    internal class CompUseEffect_AddHediffWithSeverity : CompUseEffect
    {
        public CompProperties_UseEffectAddHediffWithSeverity Props => (CompProperties_UseEffectAddHediffWithSeverity)props;

        public override void DoEffect(Pawn user)
        {
            Hediff hediff = HediffMaker.MakeHediff(Props.hediffDef, user);
            if (Props.severity > 0)
            {
                hediff.Severity = Props.severity;
            }
            if (Props.partToApply != null)
            {
                BodyPartRecord part = user.RaceProps.body.GetPartsWithDef(Props.partToApply).FirstOrDefault();
                if (part != null)
                {
                    user.health.AddHediff(hediff, part);
                }
                else
                {
                    user.health.AddHediff(hediff);
                }
            }
            else
            {
                user.health.AddHediff(hediff);
            }
        }

        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            if (!Props.allowRepeatedUse && p.health.hediffSet.HasHediff(Props.hediffDef))
            {
                return "AlreadyHasHediff".Translate(Props.hediffDef.label);
            }
            return true;
        }
    }

    public class CompProperties_UseEffectAddHediffWithSeverity : CompProperties_UseEffect
    {
        public HediffDef hediffDef;
        public bool allowRepeatedUse;
        public float severity = -1f;
        public BodyPartDef partToApply;

        public CompProperties_UseEffectAddHediffWithSeverity()
        {
            compClass = typeof(CompUseEffect_AddHediffWithSeverity);
        }
    }
}