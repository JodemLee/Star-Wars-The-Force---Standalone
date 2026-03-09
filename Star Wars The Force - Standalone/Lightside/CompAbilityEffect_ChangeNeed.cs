using RimWorld;
using Verse;

namespace TheForce_Standalone.Lightside
{
    internal class CompAbilityEffect_ChangeNeed : CompAbilityEffect
    {
        public new CompProperties_AbilityChangeNeed Props => (CompProperties_AbilityChangeNeed)props;

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            base.Valid(target, throwMessages);
            if (target.Pawn == null || target.Pawn.needs == null || target.Pawn.needs.TryGetNeed(Props.needDef) == null)
            {
                return false;
            }
            return true;
            
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            if (target.Pawn != null)
            {
                var targetNeed = target.Pawn.needs.TryGetNeed(Props.needDef);
                if (target.Pawn.needs != null && targetNeed != null)
                {
                    if (Props.scalingStat != null)
                    {
                        var finalValue = parent.pawn.GetStatValue(Props.scalingStat) * Props.value;
                        targetNeed.CurLevel += finalValue;
                    }
                    else
                    {
                        targetNeed.CurLevel += Props.value;
                    } 
                }
            }
        }
    }

    public class CompProperties_AbilityChangeNeed : CompProperties_AbilityEffect
    {
        public NeedDef needDef;
        public float value;
        public StatDef scalingStat;

        public CompProperties_AbilityChangeNeed()
        {
            compClass = typeof(CompAbilityEffect_ChangeNeed);
        }
    }

}
