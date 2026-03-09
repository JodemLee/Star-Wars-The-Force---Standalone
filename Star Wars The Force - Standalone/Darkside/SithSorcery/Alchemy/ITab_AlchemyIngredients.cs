using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace TheForce_Standalone.Darkside.SithSorcery.Alchemy
{
    public class ITab_AlchemyCrafting : ITab
    {
        private Building_AlchemyBench SelBench => (Building_AlchemyBench)base.SelThing;

        private Vector2 scrollPosition;
        private float viewHeight;
        private AlchemySlot[] slots = new AlchemySlot[9];
        private int selectedSlot = -1;
        private List<ThingDef> availableIngredients;
        private Vector2 ingredientScrollPos;
        private float ingredientViewHeight;
        private static readonly Vector2 WinSize = new Vector2(580f, 620f);

        public ITab_AlchemyCrafting()
        {
            size = WinSize;
            labelKey = "TabAlchemy";

            for (int i = 0; i < 9; i++)
                slots[i] = new AlchemySlot();
        }

        protected override void FillTab()
        {
            Rect rect = new Rect(0f, 0f, WinSize.x, WinSize.y).ContractedBy(10f);

            DrawInventoryBar(rect);

            float midY = rect.y + 60f;

            Rect gridRect = new Rect(rect.x, midY, 300f, 300f);
            DrawCraftingGrid(gridRect);

            Rect configRect = new Rect(rect.x + 320f, midY, rect.width - 330f, 300f);
            if (selectedSlot >= 0 && selectedSlot < slots.Length)
                DrawSlotConfig(configRect, slots[selectedSlot]);
            else
                DrawNoSlotSelected(configRect);

            Rect craftRect = new Rect(rect.x + rect.width * 0.35f, rect.y + rect.height - 60f,
                rect.width * 0.3f, 40f);
            DrawCraftButton(craftRect);
        }

        private void DrawInventoryBar(Rect rect)
        {
            Rect invRect = new Rect(rect.x, rect.y, rect.width, 50f);
            Widgets.DrawBox(invRect);

            float x = invRect.x + 5f;
            float y = invRect.y + 5f;
            float slotSize = 40f;

            Text.Anchor = TextAnchor.MiddleCenter;

            foreach (Thing thing in SelBench.storedMaterials)
            {
                Rect thingRect = new Rect(x, y, slotSize, slotSize);

                Widgets.ThingIcon(thingRect, thing);

                GUI.color = Color.white;
                Text.Anchor = TextAnchor.LowerRight;
                Widgets.Label(new Rect(thingRect.x, thingRect.y, slotSize - 2f, slotSize - 2f),
                    thing.stackCount.ToString());

                TooltipHandler.TipRegion(thingRect, thing.LabelCap);

                x += slotSize + 5f;
                if (x + slotSize > invRect.x + invRect.width)
                    break;
            }

            Text.Anchor = TextAnchor.UpperLeft;
        }

        private bool IsSlotSatisfied(int slotIndex)
        {
            AlchemySlot slot = slots[slotIndex];
            if (slot.ingredient == null || slot.requiredAmount <= 0)
                return false;

            int total = 0;
            foreach (Thing thing in SelBench.storedMaterials)
            {
                if (thing.def == slot.ingredient)
                    total += thing.stackCount;
            }

            return total >= slot.requiredAmount;
        }

        private void DrawCraftingGrid(Rect rect)
        {
            Widgets.DrawBox(rect);

            float slotSize = rect.width / 3f - 5f;
            float startX = rect.x + 5f;
            float startY = rect.y + 5f;

            for (int i = 0; i < 9; i++)
            {
                int row = i / 3;
                int col = i % 3;

                Rect slotRect = new Rect(
                    startX + col * (slotSize + 5f),
                    startY + row * (slotSize + 5f),
                    slotSize,
                    slotSize
                );

                if (selectedSlot == i)
                    Widgets.DrawHighlightSelected(slotRect);
                else
                    Widgets.DrawBox(slotRect);

                AlchemySlot slot = slots[i];
                if (slot.ingredient != null)
                {
                    Widgets.ThingIcon(slotRect.ContractedBy(5f), slot.ingredient);

                    Text.Anchor = TextAnchor.LowerRight;
                    GUI.color = Color.white;
                    Widgets.Label(new Rect(slotRect.x, slotRect.y, slotRect.width - 5f, slotRect.height - 5f),
                        slot.requiredAmount.ToString());

                    if (IsSlotSatisfied(i))
                    {
                        GUI.color = Color.green;
                        Widgets.Label(new Rect(slotRect.x + 5f, slotRect.y + 5f, 20f, 20f), "✓");
                    }
                }
                else
                {
                    GUI.color = Color.gray;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(slotRect, "+");
                }

                if (Widgets.ButtonInvisible(slotRect))
                {
                    selectedSlot = i;
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }

                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        private void DrawSlotConfig(Rect rect, AlchemySlot slot)
        {
            Widgets.DrawBox(rect);

            float y = rect.y + 10f;

            if (slot.ingredient != null)
            {
                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(rect.x + 10f, y, rect.width - 20f, 30f),
                    slot.ingredient.LabelCap);
                Text.Font = GameFont.Small;
                y += 40f;

                int maxAvailable = 0;
                if (slot.ingredient != null)
                {
                    foreach (Thing thing in SelBench.Map.listerThings.ThingsOfDef(slot.ingredient))
                    {
                        if (!thing.IsForbidden(Faction.OfPlayer) && thing.IsInAnyStorage())
                            maxAvailable += thing.stackCount;
                    }
                }

                Widgets.Label(new Rect(rect.x + 10f, y, rect.width - 20f, 25f),
                    $"Required amount: (Max available: {maxAvailable})");
                y += 25f;

                float sliderVal = slot.requiredAmount;
                Rect sliderRect = new Rect(rect.x + 10f, y, rect.width - 20f, 20f);
                sliderVal = Widgets.HorizontalSlider(sliderRect, sliderVal, 1f, maxAvailable, true);
                slot.requiredAmount = (int)sliderVal;
                y += 30f;

                Rect inputRect = new Rect(rect.x + 10f, y, rect.width - 20f, 25f);
                string amountString = slot.requiredAmount.ToString();
                Widgets.Label(new Rect(inputRect.x, inputRect.y, 60f, 25f), "Amount:");

                Rect textFieldRect = new Rect(inputRect.x + 70f, inputRect.y, inputRect.width - 70f, 25f);
                string textInput = Widgets.TextField(textFieldRect, amountString);

                if (int.TryParse(textInput, out int newAmount))
                {
                    slot.requiredAmount = Mathf.Clamp(newAmount, 1, maxAvailable);
                }
                y += 35f;

                float buttonWidth = (rect.width - 30f) / 4f;
                float buttonX = rect.x + 10f;

                if (Widgets.ButtonText(new Rect(buttonX, y, buttonWidth, 25f), "1"))
                {
                    slot.requiredAmount = 1;
                }
                buttonX += buttonWidth + 5f;

                if (Widgets.ButtonText(new Rect(buttonX, y, buttonWidth, 25f), "5"))
                {
                    slot.requiredAmount = Math.Min(5, maxAvailable);
                }
                buttonX += buttonWidth + 5f;

                if (Widgets.ButtonText(new Rect(buttonX, y, buttonWidth, 25f), "10"))
                {
                    slot.requiredAmount = Math.Min(10, maxAvailable);
                }
                buttonX += buttonWidth + 5f;

                if (Widgets.ButtonText(new Rect(buttonX, y, buttonWidth, 25f), "Max"))
                {
                    slot.requiredAmount = maxAvailable;
                }
                y += 35f;

                Rect clearRect = new Rect(rect.x + 10f, y, rect.width - 20f, 30f);
                if (Widgets.ButtonText(clearRect, "Clear Slot"))
                {
                    slot.ingredient = null;
                    slot.requiredAmount = 0;
                }
                y += 40f;
            }

            Rect changeRect = new Rect(rect.x + 10f, y, rect.width - 20f, 30f);
            if (Widgets.ButtonText(changeRect, slot.ingredient == null ? "Select Ingredient" : "Change Ingredient"))
            {
                Find.WindowStack.Add(new FloatMenu(GetIngredientOptions(slot)));
            }
        }

        private List<FloatMenuOption> GetIngredientOptions(AlchemySlot slot)
        {
            var options = new List<FloatMenuOption>();

            var ingredientGroups = SelBench.Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver)
                .Where(t => t.IsInAnyStorage() && !t.IsForbidden(Faction.OfPlayer))
                .GroupBy(t => t.def)
                .Select(g => new {
                    def = g.Key,
                    totalAvailable = g.Sum(t => t.stackCount)
                })
                .OrderBy(g => g.def.label);

            foreach (var ingredient in ingredientGroups)
            {
                string label = $"{ingredient.def.LabelCap} ({ingredient.totalAvailable} available)";

                options.Add(new FloatMenuOption(label, delegate
                {
                    slot.ingredient = ingredient.def;
                    if (slot.requiredAmount <= 0)
                        slot.requiredAmount = Math.Min(1, ingredient.totalAvailable);
                }, ingredient.def));
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("No ingredients available", null));
            }

            return options;
        }

        private void DrawNoSlotSelected(Rect rect)
        {
            Widgets.DrawBox(rect);

            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.gray;
            Widgets.Label(rect, "Select a slot to configure");
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        private void DrawCraftButton(Rect rect)
        {
            Dictionary<ThingDef, int> requiredIngredients = new Dictionary<ThingDef, int>();

            for (int i = 0; i < slots.Length; i++)
            {
                AlchemySlot slot = slots[i];
                if (slot.ingredient != null && slot.requiredAmount > 0)
                {
                    if (!requiredIngredients.ContainsKey(slot.ingredient))
                        requiredIngredients[slot.ingredient] = 0;
                    requiredIngredients[slot.ingredient] += slot.requiredAmount;
                }
            }

            bool hasIngredients = requiredIngredients.Count > 0;
            GUI.color = hasIngredients ? Color.white : Color.gray;

            if (Widgets.ButtonText(rect, "Craft") && hasIngredients)
            {
                RecipeDef matchingRecipe = FindRecipeForIngredients(requiredIngredients);

                if (matchingRecipe == null)
                {
                    Messages.Message("No matching recipe found for these ingredients", MessageTypeDefOf.RejectInput);
                    return;
                }

                bool jobsCreated = SelBench.TryStartHaulingIngredients(requiredIngredients, matchingRecipe);

                if (jobsCreated)
                {
                    for (int i = 0; i < slots.Length; i++)
                    {
                        slots[i].ingredient = null;
                        slots[i].requiredAmount = 0;
                    }
                    selectedSlot = -1;
                }
            }

            GUI.color = Color.white;
        }

        private RecipeDef FindRecipeForIngredients(Dictionary<ThingDef, int> ingredients)
        {
            foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
            {
                if (recipe.ingredients.Count != ingredients.Count)
                    continue;

                bool matches = true;
                foreach (IngredientCount ing in recipe.ingredients)
                {
                    ThingDef requiredDef = ing.filter.AllowedThingDefs.FirstOrDefault();
                    if (requiredDef == null)
                    {
                        matches = false;
                        break;
                    }

                    if (!ingredients.TryGetValue(requiredDef, out int totalAmount))
                    {
                        matches = false;
                        break;
                    }

                    if (totalAmount < ing.GetBaseCount())
                    {
                        matches = false;
                        break;
                    }
                }

                if (matches)
                    return recipe;
            }

            return null;
        }
    }

    public class AlchemySlot : IExposable
    {
        public ThingDef ingredient;
        public int requiredAmount;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref ingredient, "ingredient");
            Scribe_Values.Look(ref requiredAmount, "requiredAmount");
        }
    }
}