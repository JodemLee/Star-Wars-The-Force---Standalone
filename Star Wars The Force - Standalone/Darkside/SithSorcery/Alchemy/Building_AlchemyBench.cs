using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace TheForce_Standalone.Darkside.SithSorcery.Alchemy
{
    public class Building_AlchemyBench : Building_WorkTable, IThingHolder
    {
        public List<RecipeDef> availableRecipes;
        private RecipeDef currentMatchingRecipe;
        private RecipeDef targetRecipeForHauling;
        public Dictionary<ThingDef, int> pendingIngredients;
        private Dictionary<ThingDef, int> ingredientCounts = new Dictionary<ThingDef, int>();
        private int scanTimer;
        private const int ScanInterval = 60;
        private int formingTicksRemaining;
        private int formingTicksTotal;
        private RecipeDef currentFormingRecipe;
        private bool isForming;
        public ThingOwner<Thing> storedMaterials;
        private Dictionary<ThingDef, int> lastCounts = new Dictionary<ThingDef, int>();
        private int completionCooldown = 0;
        private const int CompletionCooldownTicks = 250;
        private HashSet<RecipeDef> unlockedRecipes = new HashSet<RecipeDef>();
        private HashSet<RecipeDef> completedRecipes = new HashSet<RecipeDef>();

        [Unsaved(false)]
        private Effecter progressBar;

        public bool Active => targetRecipeForHauling != null && pendingIngredients != null && pendingIngredients.Count > 0;
        public bool NeedsIngredients => Active && pendingIngredients != null && pendingIngredients.Any(kvp => StoredCountOf(kvp.Key) < kvp.Value);
        public bool IsWaitingForIngredients => Active && NeedsIngredients;
        public bool IsForming => isForming;
        public float FormingProgress => isForming ? 1f - ((float)formingTicksRemaining / formingTicksTotal) : 0f;

        public bool IsRecipeUnlocked(RecipeDef recipe)
        {
            return unlockedRecipes.Contains(recipe);
        }

        public IEnumerable<RecipeDef> GetUnlockedRecipes()
        {
            foreach (RecipeDef recipe in def.AllRecipes)
            {
                if (unlockedRecipes.Contains(recipe))
                    yield return recipe;
            }
        }

        public Building_AlchemyBench()
        {
            storedMaterials = new ThingOwner<Thing>(this);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            if (!respawningAfterLoad || unlockedRecipes == null)
            {
                unlockedRecipes = new HashSet<RecipeDef>();
                foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefs)
                {
                    var extension = recipe.GetModExtension<AlchemyRecipeExtension>();
                    if (extension != null && extension.startsUnlocked)
                        unlockedRecipes.Add(recipe);
                }
            }
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (progressBar != null)
            {
                progressBar.Cleanup();
                progressBar = null;
            }
            storedMaterials.ClearAndDestroyContents();
            base.DeSpawn(mode);
        }

        protected override void Tick()
        {
            base.Tick();

            if (completionCooldown > 0)
            {
                completionCooldown--;
                return;
            }

            if (isForming)
            {
                if (progressBar == null)
                {
                    progressBar = EffecterDefOf.ProgressBarAlwaysVisible.Spawn();
                }

                progressBar.EffectTick(new TargetInfo(Position, Map), TargetInfo.Invalid);

                MoteProgressBar mote = ((SubEffecter_ProgressBar)progressBar.children[0]).mote;
                if (mote != null)
                {
                    mote.progress = FormingProgress;
                    mote.offsetZ = (Rotation == Rot4.North) ? 0.5f : -0.5f;
                }

                formingTicksRemaining--;
                if (formingTicksRemaining <= 0)
                {
                    CompleteForming();
                }
                return;
            }

            if (progressBar != null)
            {
                progressBar.Cleanup();
                progressBar = null;
            }

            bool inventoryChanged = false;
            foreach (Thing thing in storedMaterials)
            {
                int currentCount = thing.stackCount;
                if (!lastCounts.TryGetValue(thing.def, out int lastCount) || lastCount != currentCount)
                {
                    inventoryChanged = true;
                    break;
                }
            }

            if (inventoryChanged)
            {
                lastCounts.Clear();
                foreach (Thing thing in storedMaterials)
                {
                    lastCounts[thing.def] = thing.stackCount;
                }
                ScanForMatchingRecipe();
            }

            scanTimer++;
            if (scanTimer >= ScanInterval)
            {
                scanTimer = 0;
                ScanForMatchingRecipe();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref currentMatchingRecipe, "currentMatchingRecipe");
            Scribe_Defs.Look(ref targetRecipeForHauling, "targetRecipeForHauling");
            Scribe_Collections.Look(ref pendingIngredients, "pendingIngredients", LookMode.Def, LookMode.Value);
            Scribe_Deep.Look(ref storedMaterials, "storedMaterials", this);
            Scribe_Defs.Look(ref currentFormingRecipe, "currentFormingRecipe");
            Scribe_Values.Look(ref formingTicksRemaining, "formingTicksRemaining", 0);
            Scribe_Values.Look(ref formingTicksTotal, "formingTicksTotal", 0);
            Scribe_Values.Look(ref isForming, "isForming", false);
            Scribe_Values.Look(ref completionCooldown, "completionCooldown", 0);
            Scribe_Collections.Look(ref unlockedRecipes, "unlockedRecipes", LookMode.Def);
            Scribe_Collections.Look(ref completedRecipes, "completedRecipes", LookMode.Def);

            if (unlockedRecipes == null)
                unlockedRecipes = new HashSet<RecipeDef>();
            if (completedRecipes == null)
                completedRecipes = new HashSet<RecipeDef>();
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, storedMaterials);
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return storedMaterials;
        }

        public bool Accepts(Thing thing)
        {
            if (pendingIngredients == null || !pendingIngredients.ContainsKey(thing.def))
                return false;

            int storedCount = StoredCountOf(thing.def);
            if (storedCount >= pendingIngredients[thing.def])
                return false;

            return true;
        }

        public int StoredCountOf(ThingDef def)
        {
            return storedMaterials.TotalStackCountOfDef(def);
        }

        public bool TryStartHaulingIngredients(Dictionary<ThingDef, int> requiredIngredients, RecipeDef targetRecipe)
        {
            foreach (var kvp in requiredIngredients)
            {
                int totalAvailable = Map.listerThings.ThingsOfDef(kvp.Key)
                    .Where(t => !t.IsForbidden(Faction.OfPlayer) && t.IsInAnyStorage() && t.stackCount > 0)
                    .Sum(t => t.stackCount);

                if (totalAvailable < kvp.Value)
                {
                    Messages.Message($"Not enough {kvp.Key.LabelCap}. Need {kvp.Value}, have {totalAvailable}", MessageTypeDefOf.RejectInput);
                    return false;
                }
            }

            targetRecipeForHauling = targetRecipe;
            pendingIngredients = new Dictionary<ThingDef, int>(requiredIngredients);

            Messages.Message($"Alchemy bench now accepting: {string.Join(", ", requiredIngredients.Select(kvp => $"{kvp.Value}x {kvp.Key.LabelCap}"))}", MessageTypeDefOf.TaskCompletion);

            return true;
        }

        public void Notify_IngredientReceived(Thing thing)
        {
            if (pendingIngredients == null || !pendingIngredients.ContainsKey(thing.def))
                return;

            ScanForMatchingRecipe();
        }

        public void StartCraftingWithIngredients(RecipeDef recipe, Dictionary<ThingDef, int> ingredientsToUse)
        {
            if (isForming || completionCooldown > 0)
                return;

            foreach (var kvp in ingredientsToUse)
            {
                int remainingToRemove = kvp.Value;
                for (int i = storedMaterials.Count - 1; i >= 0; i--)
                {
                    Thing thing = storedMaterials[i];
                    if (thing.def == kvp.Key)
                    {
                        int countToRemove = Math.Min(remainingToRemove, thing.stackCount);
                        thing.SplitOff(countToRemove);
                        remainingToRemove -= countToRemove;

                        if (thing.stackCount <= 0)
                            storedMaterials.Remove(thing);

                        if (remainingToRemove <= 0)
                            break;
                    }
                }
            }

            currentFormingRecipe = recipe;
            formingTicksTotal = recipe.formingTicks > 0 ? recipe.formingTicks : (int)recipe.workAmount;
            formingTicksRemaining = formingTicksTotal;
            isForming = true;
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
        }

        private void CompleteForming()
        {
            if (!isForming || currentFormingRecipe == null)
                return;

            if (!unlockedRecipes.Contains(currentFormingRecipe))
            {
                unlockedRecipes.Add(currentFormingRecipe);
                Messages.Message($"Recipe unlocked: {currentFormingRecipe.LabelCap}", MessageTypeDefOf.TaskCompletion);
            }

            completedRecipes.Add(currentFormingRecipe);

            var extension = currentFormingRecipe.GetModExtension<AlchemyRecipeExtension>();
            if (extension != null)
            {
                if (extension.unlocksWhenCompleted != null &&
                    !unlockedRecipes.Contains(extension.unlocksWhenCompleted))
                {
                    if (ArePrerequisitesMet(extension.unlocksWhenCompleted))
                    {
                        unlockedRecipes.Add(extension.unlocksWhenCompleted);
                        Messages.Message($"New alchemy recipe unlocked: {extension.unlocksWhenCompleted.LabelCap}",
                            MessageTypeDefOf.TaskCompletion);
                    }
                }

                if (extension.prerequisiteRecipes != null && extension.prerequisiteRecipes.Count > 0)
                {
                    foreach (RecipeDef recipe in extension.prerequisiteRecipes)
                    {
                        if (!unlockedRecipes.Contains(recipe) && ArePrerequisitesMet(recipe))
                        {
                            unlockedRecipes.Add(recipe);
                            Messages.Message($"New alchemy recipe unlocked: {recipe.LabelCap}",
                                MessageTypeDefOf.TaskCompletion);
                        }
                    }
                }
            }

            RecipeDef completedRecipe = currentFormingRecipe;
            currentFormingRecipe = null;
            formingTicksRemaining = 0;
            formingTicksTotal = 0;
            isForming = false;
            pendingIngredients = null;
            targetRecipeForHauling = null;
            lastCounts.Clear();
            currentMatchingRecipe = null;

            completionCooldown = CompletionCooldownTicks;

            if (completedRecipe.products != null)
            {
                foreach (var product in completedRecipe.products)
                {
                    if (product.thingDef.category == ThingCategory.Pawn)
                    {
                        IntVec3 spawnSpot = InteractionCell;
                        for (int i = 0; i < 8; i++)
                        {
                            IntVec3 checkPos = InteractionCell + GenAdj.AdjacentCells[i];
                            if (checkPos.InBounds(Map) && checkPos.Walkable(Map) && checkPos.GetFirstPawn(Map) == null)
                            {
                                spawnSpot = checkPos;
                                break;
                            }
                        }

                        PawnKindDef kindDef = PawnKindDef.Named(product.thingDef.defName) ?? PawnKindDefOf.Colonist;
                        PawnGenerationRequest request = new PawnGenerationRequest(
                            kind: kindDef,
                            faction: Faction.OfPlayer,
                            context: PawnGenerationContext.NonPlayer,
                            forceGenerateNewPawn: true,
                            canGeneratePawnRelations: false,
                            fixedBiologicalAge: 20,
                            fixedChronologicalAge: 20
                        );

                        Pawn newPawn = PawnGenerator.GeneratePawn(request);
                        if (newPawn != null)
                        {
                            newPawn.health.Notify_Resurrected();
                            GenSpawn.Spawn(newPawn, spawnSpot, Map, Rot4.Random);
                        }
                    }
                    else
                    {
                        Thing thing = ThingMaker.MakeThing(product.thingDef);
                        thing.stackCount = product.count;

                        bool spawned = false;
                        for (int i = 0; i < 8; i++)
                        {
                            IntVec3 checkPos = InteractionCell + GenAdj.AdjacentCells[i];
                            if (checkPos.InBounds(Map) && checkPos.Walkable(Map))
                            {
                                GenSpawn.Spawn(thing, checkPos, Map);
                                spawned = true;
                                break;
                            }
                        }

                        if (!spawned)
                            GenSpawn.Spawn(thing, InteractionCell, Map);
                    }
                }
            }
        }

        private bool ArePrerequisitesMet(RecipeDef recipe)
        {
            var extension = recipe.GetModExtension<AlchemyRecipeExtension>();
            if (extension == null)
                return true;

            if (extension.prerequisiteRecipes != null && extension.prerequisiteRecipes.Count > 0)
            {
                foreach (RecipeDef prereq in extension.prerequisiteRecipes)
                {
                    if (!completedRecipes.Contains(prereq))
                        return false;
                }
            }

            if (extension.unlocksWhenCompleted != null)
            {
                return completedRecipes.Contains(extension.unlocksWhenCompleted);
            }

            return true;
        }

        public void UnlockRecipe(RecipeDef recipe)
        {
            if (recipe != null && !unlockedRecipes.Contains(recipe))
            {
                unlockedRecipes.Add(recipe);
                Messages.Message($"Recipe unlocked: {recipe.LabelCap}", MessageTypeDefOf.TaskCompletion);
            }
        }

        private void ScanForMatchingRecipe()
        {
            if (isForming || completionCooldown > 0 || storedMaterials.Count == 0)
            {
                currentMatchingRecipe = null;
                return;
            }

            ingredientCounts.Clear();
            foreach (Thing thing in storedMaterials)
            {
                if (!ingredientCounts.ContainsKey(thing.def))
                    ingredientCounts[thing.def] = 0;
                ingredientCounts[thing.def] += thing.stackCount;
            }

            if (targetRecipeForHauling != null && pendingIngredients != null)
            {
                bool allIngredientsPresent = true;
                foreach (var kvp in pendingIngredients)
                {
                    ingredientCounts.TryGetValue(kvp.Key, out int availableCount);
                    if (availableCount < kvp.Value)
                    {
                        allIngredientsPresent = false;
                        break;
                    }
                }

                if (allIngredientsPresent)
                {
                    StartCraftingWithIngredients(targetRecipeForHauling, pendingIngredients);
                    targetRecipeForHauling = null;
                    pendingIngredients = null;
                    return;
                }
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            if (Prefs.DevMode && DebugSettings.godMode)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DEV: Complete Production",
                    defaultDesc = "Instantly completes the current forming process.",
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/LaunchReport", true) ?? BaseContent.BadTex,
                    action = delegate
                    {
                        if (isForming && currentFormingRecipe != null)
                        {
                            formingTicksRemaining = 0;
                            Messages.Message("Production completed instantly.", MessageTypeDefOf.TaskCompletion);
                        }
                        else
                        {
                            Messages.Message("No production in progress.", MessageTypeDefOf.RejectInput);
                        }
                    }
                };

                yield return new Command_Action
                {
                    defaultLabel = "DEV: Empty Storage",
                    defaultDesc = "Ejects all materials from the bench's storage onto the ground.",
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel", true) ?? BaseContent.BadTex,
                    action = delegate
                    {
                        if (storedMaterials != null && storedMaterials.Count > 0)
                        {
                            int count = storedMaterials.Count;
                            List<Thing> itemsToEject = new List<Thing>();
                            foreach (Thing thing in storedMaterials)
                            {
                                itemsToEject.Add(thing);
                            }

                            foreach (Thing thing in itemsToEject)
                            {
                                if (storedMaterials.Contains(thing))
                                {
                                    storedMaterials.Remove(thing);
                                    GenPlace.TryPlaceThing(thing, InteractionCell, Map, ThingPlaceMode.Near);
                                }
                            }

                            lastCounts.Clear();
                            Messages.Message($"Ejected {count} items from storage.", MessageTypeDefOf.TaskCompletion);
                        }
                        else
                        {
                            Messages.Message("Storage is already empty.", MessageTypeDefOf.RejectInput);
                        }
                    }
                };

                yield return new Command_Action
                {
                    defaultLabel = "DEV: Cancel & Refund",
                    defaultDesc = "Cancels current production and ejects all materials to the ground.",
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel", true) ?? BaseContent.BadTex,
                    action = delegate
                    {
                        if (storedMaterials != null && storedMaterials.Count > 0)
                        {
                            List<Thing> itemsToEject = new List<Thing>();
                            foreach (Thing thing in storedMaterials)
                            {
                                itemsToEject.Add(thing);
                            }

                            foreach (Thing thing in itemsToEject)
                            {
                                if (storedMaterials.Contains(thing))
                                {
                                    storedMaterials.Remove(thing);
                                    GenPlace.TryPlaceThing(thing, InteractionCell, Map, ThingPlaceMode.Near);
                                }
                            }
                        }

                        if (pendingIngredients != null && pendingIngredients.Count > 0)
                        {
                            foreach (var kvp in pendingIngredients)
                            {
                                Thing thing = ThingMaker.MakeThing(kvp.Key);
                                thing.stackCount = kvp.Value;
                                GenPlace.TryPlaceThing(thing, InteractionCell, Map, ThingPlaceMode.Near);
                            }
                        }

                        if (isForming && currentFormingRecipe != null)
                        {
                            foreach (IngredientCount ingredient in currentFormingRecipe.ingredients)
                            {
                                ThingDef requiredDef = ingredient.filter.AllowedThingDefs.FirstOrDefault();
                                if (requiredDef != null)
                                {
                                    int requiredCount = (int)ingredient.GetBaseCount();
                                    Thing thing = ThingMaker.MakeThing(requiredDef);
                                    thing.stackCount = requiredCount;
                                    GenPlace.TryPlaceThing(thing, InteractionCell, Map, ThingPlaceMode.Near);
                                }
                            }
                        }

                        currentMatchingRecipe = null;
                        targetRecipeForHauling = null;
                        pendingIngredients = null;
                        ingredientCounts.Clear();
                        currentFormingRecipe = null;
                        formingTicksRemaining = 0;
                        formingTicksTotal = 0;
                        isForming = false;
                        lastCounts.Clear();

                        Messages.Message("Production cancelled and all materials ejected.", MessageTypeDefOf.TaskCompletion);
                    }
                };

                yield return new Command_Action
                {
                    defaultLabel = "DEV: Hard Reset",
                    defaultDesc = "Completely resets the bench to idle state without ejecting materials.",
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel", true) ?? BaseContent.BadTex,
                    action = delegate
                    {
                        currentMatchingRecipe = null;
                        targetRecipeForHauling = null;
                        pendingIngredients = null;
                        ingredientCounts.Clear();
                        currentFormingRecipe = null;
                        formingTicksRemaining = 0;
                        formingTicksTotal = 0;
                        isForming = false;
                        lastCounts.Clear();
                        completionCooldown = 0;

                        Messages.Message("Bench reset to idle state.", MessageTypeDefOf.TaskCompletion);
                    }
                };

                yield return new Command_Action
                {
                    defaultLabel = "DEV: Unlock All Recipes",
                    defaultDesc = "Unlocks all alchemy recipes.",
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/LaunchReport", true) ?? BaseContent.BadTex,
                    action = delegate
                    {
                        foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefs)
                        {
                            unlockedRecipes.Add(recipe);
                        }
                        Messages.Message("All recipes unlocked.", MessageTypeDefOf.TaskCompletion);
                    }
                };
            }
        }

        public override string GetInspectString()
        {
            StringBuilder sb = new StringBuilder();

            string baseInspect = base.GetInspectString();
            if (!baseInspect.NullOrEmpty())
                sb.Append(baseInspect);

            string compsText = InspectStringPartsFromComps();
            if (!compsText.NullOrEmpty())
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append(compsText);
            }

            if (isForming)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append($"Forming: {currentFormingRecipe?.label ?? "Unknown"}");
                sb.AppendLine();
                sb.Append($"Progress: {FormingProgress.ToStringPercent()}");
                sb.AppendLine();
                sb.Append($"Time remaining: {formingTicksRemaining.ToStringTicksToPeriod()}");
            }
            else if (completionCooldown > 0)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append("Cooldown...");
            }
            else if (IsWaitingForIngredients)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append("Waiting for ingredients:");
                foreach (var kvp in pendingIngredients)
                {
                    int stored = StoredCountOf(kvp.Key);
                    sb.AppendLine();
                    sb.Append($"  {kvp.Key.LabelCap}: {stored}/{kvp.Value}");
                }
            }

            return sb.ToString();
        }
    }
}