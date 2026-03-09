using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TheForce_Standalone.Generic
{
    internal class CompUseEffect_AddRandomHediff : CompUseEffect
    {
        public CompProperties_UseEffectAddRandomHediff Props => (CompProperties_UseEffectAddRandomHediff)props;

        public override void DoEffect(Pawn user)
        {
            if (Props.hediffDefs == null || Props.hediffDefs.Count == 0)
                return;

            HediffDef selectedHediff = Props.hediffDefs.RandomElement();

            Hediff hediff = HediffMaker.MakeHediff(selectedHediff, user);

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
            if (!Props.allowRepeatedUse)
            {
                foreach (HediffDef hediffDef in Props.hediffDefs)
                {
                    if (p.health.hediffSet.HasHediff(hediffDef))
                    {
                        return "AlreadyHasHediff".Translate(hediffDef.label);
                    }
                }
            }
            return true;
        }
    }

    public class CompProperties_UseEffectAddRandomHediff : CompProperties_UseEffect
    {
        public List<HediffDef> hediffDefs;
        public bool allowRepeatedUse;
        public float severity = -1f;
        public BodyPartDef partToApply;

        public CompProperties_UseEffectAddRandomHediff()
        {
            compClass = typeof(CompUseEffect_AddRandomHediff);
        }
    }
}