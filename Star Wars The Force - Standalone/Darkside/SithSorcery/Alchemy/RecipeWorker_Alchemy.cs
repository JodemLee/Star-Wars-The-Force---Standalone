using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace TheForce_Standalone.Darkside.SithSorcery.Alchemy
{
    public class RecipeWorker_Alchemy : RecipeWorker
    {
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (thing is Building_AlchemyBench bench)
            {
                return bench.IsRecipeUnlocked(recipe);
            }
            return base.AvailableOnNow(thing, part);
        }
    }
}
