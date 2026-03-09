using System.Collections.Generic;
using Verse;

namespace TheForce_Standalone.Darkside.SithSorcery.Alchemy
{
    public class AlchemyRecipeExtension : DefModExtension
    {
        public bool startsUnlocked = false;
        public RecipeDef unlocksWhenCompleted;
        public List<RecipeDef> prerequisiteRecipes;
        public bool showInBillsTab = true;
    }
}
