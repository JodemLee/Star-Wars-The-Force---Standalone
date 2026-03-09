using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;


namespace TheForce_Standalone.Darkside.SithSorcery.Alchemy {
public class RecipeWorker_Transmutation : RecipeWorker
{
    private Thing targetItem;

    public override void ConsumeIngredient(Thing ingredient, RecipeDef recipe, Map map)
    {
        if (ingredient.def.IsStuff)
        {
            ingredient.Destroy();
        }
        else if (ingredient.def.MadeFromStuff)
        {
            targetItem = ingredient;
        }
    }

    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
        if (targetItem != null)
        {
            Thing stuffMaterial = ingredients.FirstOrDefault(i => i.def.IsStuff);

            if (stuffMaterial != null)
            {
                float hitPointPercent = (float)targetItem.HitPoints / targetItem.MaxHitPoints;
                targetItem.SetStuffDirect(stuffMaterial.def);

                StatDefOf.MaxHitPoints.Worker.ClearCacheForThing(targetItem);

                float newMax = targetItem.MaxHitPoints;
                targetItem.HitPoints = Mathf.CeilToInt(hitPointPercent * newMax);
                targetItem.Notify_ColorChanged();

                if (billDoer != null && targetItem.Map != null)
                {
                    MoteMaker.ThrowText(targetItem.DrawPos, targetItem.Map, "Transmuted", 3f);
                }
            }

            targetItem = null;
        }

        base.Notify_IterationCompleted(billDoer, ingredients);
    }
}
}