using RimWorld;
using Verse;

namespace TheForce_Standalone.Generic
{
    internal class HediffComp_MindControlled : HediffComp
    {
        private Faction originalFaction;
        public HediffCompProperties_MindControlled Props => (HediffCompProperties_MindControlled)props;

        public override void CompPostMake()
        {
            base.CompPostMake();
            Pawn pawn = this.Pawn;
            originalFaction = pawn.Faction;
            pawn.SetFaction(Faction.OfPlayer);
        }

        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();
            RevertFaction();
        }

        private void RevertFaction()
        {
            if (Pawn != null && !Pawn.Dead)
            {
                Pawn.SetFaction(originalFaction);
            }
        }
    }

    public class HediffCompProperties_MindControlled : HediffCompProperties
    {
        public HediffCompProperties_MindControlled()
        {
            this.compClass = typeof(HediffComp_MindControlled);
        }
    }
}
