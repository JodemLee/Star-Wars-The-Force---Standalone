using RimWorld;
using Verse;

namespace TheForce_Standalone.HediffComps
{
    internal class HediffComp_GiveTrait : HediffComp
    {
        public HediffCompProperties_GiveTrait Props => (HediffCompProperties_GiveTrait)props;

        private bool traitAdded = false;

        public override void CompPostMake()
        {
            base.CompPostMake();

            if (Props?.traitDef == null || parent.pawn?.story == null)
                return;

            Trait existingTrait = parent.pawn.story.traits.GetTrait(Props.traitDef);

            if (existingTrait == null)
            {
                Trait newTrait = new Trait(Props.traitDef, Props.degree, false);
                parent.pawn.story.traits.GainTrait(newTrait);
                traitAdded = true;
            }
        }

        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();

            if (Props?.traitDef == null || parent.pawn?.story == null || !traitAdded)
                return;

            Trait traitToRemove = parent.pawn.story.traits.GetTrait(Props.traitDef);
            if (traitToRemove != null)
            {
                parent.pawn.story.traits.RemoveTrait(traitToRemove);
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref traitAdded, "traitAdded", false);
        }
    }

    public class HediffCompProperties_GiveTrait : HediffCompProperties
    {
        public TraitDef traitDef;
        public int degree = 1;

        public HediffCompProperties_GiveTrait()
        {
            compClass = typeof(HediffComp_GiveTrait);
        }
    }
}