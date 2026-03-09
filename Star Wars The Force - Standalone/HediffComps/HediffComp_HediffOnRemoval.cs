using System.Linq;
using Verse;

namespace TheForce_Standalone.HediffComps
{
    public class HediffCompProperties_HediffOnRemoval : HediffCompProperties
    {
        public HediffDef hediffDef;
        public float severity = -1f;
        public BodyPartDef bodyPart;

        public HediffCompProperties_HediffOnRemoval()
        {
            this.compClass = typeof(HediffComp_HediffOnRemoval);
        }
    }

    public class HediffComp_HediffOnRemoval : HediffComp
    {
        public HediffCompProperties_HediffOnRemoval Props => (HediffCompProperties_HediffOnRemoval)this.props;

        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();

            if (this.parent.pawn == null || !this.parent.pawn.Spawned)
                return;

            BodyPartRecord partToApply = null;

            if (Props.bodyPart != null)
            {
                partToApply = this.parent.pawn.RaceProps.body.GetPartsWithDef(Props.bodyPart).FirstOrDefault();
            }

            Hediff hediff = HediffMaker.MakeHediff(Props.hediffDef, this.parent.pawn, partToApply);
            if(Props.severity >0)
            {
                hediff.Severity = Props.severity;

            }
            this.parent.pawn.health.AddHediff(hediff);
        }
    }
}