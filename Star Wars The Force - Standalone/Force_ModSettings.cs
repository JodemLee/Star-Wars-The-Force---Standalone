using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using TheForce_Standalone.HarmonyPatches;
using UnityEngine;
using Verse;

namespace TheForce_Standalone
{
    public class Force_ModSettings : ModSettings
    {
        public static bool usePsycastStat = false;
        public static float offSetMultiplier = 1;
        public static int apprenticeCapacity = 1;
        public static bool darksideVisuals = false;
        public static float insanityChance = 1f;
        public static bool IncreaseDarksideOnKill = true;
        public static bool rankUpApprentice = false;
        public static bool rankUpMaster = false;
        public static int requiredGraduatedApprentices = 1;
        public static int forceXpMultiplier = 1;
        public static int requiredforceLevel = 10;
        public static bool forceUsageHardMode = true;
        [MayRequireRoyalty]
        public static bool forceTitleRequirements = true;
        public static HashSet<int> disabledAbilityHashes = new HashSet<int>();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref offSetMultiplier, "offSetMultiplier", 3f);
            Scribe_Values.Look(ref usePsycastStat, "usePsycastStat");
            Scribe_Values.Look(ref apprenticeCapacity, "apprenticeCapacity", 1);
            Scribe_Values.Look(ref insanityChance, "insanityChance", 0.25f);
            Scribe_Values.Look(ref rankUpApprentice, "rankUpApprentice", false);
            Scribe_Values.Look(ref rankUpMaster, "rankUpMaster", false);
            Scribe_Values.Look(ref requiredGraduatedApprentices, "requiredGraduatedApprentices", 1);
            Scribe_Values.Look(ref requiredforceLevel, "requiredforceLevel", 10);
            Scribe_Values.Look(ref darksideVisuals, "darksideVisuals", false);
            Scribe_Values.Look(ref forceXpMultiplier, "forceXpMultiplier", 1);
            Scribe_Values.Look(ref forceUsageHardMode, "forceUsageHardMode", false);
            Scribe_Collections.Look(ref disabledAbilityHashes, "disabledAbilityHashes", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                disabledAbilityHashes = disabledAbilityHashes ?? new HashSet<int>();
            }
        }

        public static void DisableAbility(AbilityDef def)
        {
            if (!disabledAbilityHashes.Contains(def.shortHash))
            {
                disabledAbilityHashes.Add(def.shortHash);
            }
        }

        public static void EnableAbility(AbilityDef def)
        {
            disabledAbilityHashes.Remove(def.shortHash);
        }

        public static bool IsAbilityEnabled(AbilityDef def)
        {
            return !disabledAbilityHashes.Contains(def.shortHash);
        }
    }

    public class TheForce_Mod : Mod
    {
        private enum Tab
        {
            General,
            Abilities
        }

        private Tab currentTab = Tab.General;
        Force_ModSettings settings;
        Vector2 scrollPosition = Vector2.zero;
        Vector2 abilitySettingsScrollPosition = Vector2.zero;
        public static TheForce_Mod Force_Mod;
        private Dictionary<string, bool> modExpandedStates = new Dictionary<string, bool>();
        public static bool AlienRacesActive;
        public delegate BodyTypeDef AlienRaceBodyCheckDelegate(Pawn pawn, BodyTypeDef bodytype);
        public static AlienRaceBodyCheckDelegate AlienBodyCheck;

        public TheForce_Mod(ModContentPack content) : base(content)
        {
            Force_Mod = this;
            settings = GetSettings<Force_ModSettings>();

            AlienRacesActive = ModLister.HasActiveModWithName("Humanoid Alien Races") ||
                             ModLister.AnyFromListActive(new List<string> { "erdelf.humanoidalienraces", "erdelf.humanoidalienraces.dev" });

            if (AlienRacesActive)
            {
                try
                {
                    MethodInfo method = AccessTools.Method("AlienRace.HarmonyPatches:CheckBodyType");
                    if (method != null)
                    {
                        AlienBodyCheck = (AlienRaceBodyCheckDelegate)Delegate.CreateDelegate(typeof(AlienRaceBodyCheckDelegate), method);
                    }
                    if (AlienBodyCheck == null)
                    {
                        Log.Error("TheForce_Standalone: Error locating HAR method: CheckBodyType");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"TheForce_Standalone: Failed to initialize HAR compatibility: {ex}");
                }
            }
        }
        

        public static void ShaderFromAssetBundle(ShaderTypeDef __instance, ref Shader ___shaderInt)
        {
            if (__instance is not ForceShaderDef) return;
            ___shaderInt = ForceContentDatabaseStandalone.ForceBundle.LoadAsset<Shader>(__instance.shaderPath);

            if (___shaderInt is null)
            {
                Log.Error("Force.Error.ShaderLoadFailed".Translate(__instance.shaderPath));
            }
        }

        public AssetBundle MainBundle
        {
            get
            {
                string text = RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "StandaloneOSX"
                    : RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "StandaloneWindows64"
                    : RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "StandaloneLinux64"
                    : throw new PlatformNotSupportedException("Force.Error.UnsupportedPlatform".Translate());

                string bundlePath = Path.Combine(Content.RootDir,
                    @"Asset_Bundles\" + text + "\\force_shaders.assetbundle");

                AssetBundle bundle = AssetBundle.LoadFromFile(bundlePath);

                if (bundle == null)
                {
                    Log.Error("Force.Error.BundleLoadFailed".Translate(bundlePath));
                }

                return bundle;
            }
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listingStandard = new Listing_Standard();
            listingStandard.Begin(inRect);
            Rect tabRect = new(inRect.x, inRect.y - 30f, inRect.width, 30);

            Rect generalTabRect = new Rect(tabRect.x, tabRect.y, tabRect.width / 2, tabRect.height).ContractedBy(4f);
            Rect abilitiesTabRect = new Rect(tabRect.x + tabRect.width / 2, tabRect.y, tabRect.width / 2, tabRect.height).ContractedBy(4f);

            if (Widgets.ButtonText(generalTabRect, "Force.Settings.GeneralTab".Translate()))
            {
                currentTab = Tab.General;
            }

            if (Widgets.ButtonText(abilitiesTabRect, "Force.Settings.AbilitiesTab".Translate()))
            {
                currentTab = Tab.Abilities;
            }

            listingStandard.Gap(36f);

            switch (currentTab)
            {
                case Tab.General:
                    DrawGeneralSettings(inRect);
                    break;
                case Tab.Abilities:
                    DrawAbilitiesSettings(inRect);
                    break;
            }

            listingStandard.End();
        }

        private void DrawGeneralSettings(Rect inRect)
        {
            Rect scrollRect = new(0, 0, inRect.width - 16f, 1000);
            Widgets.BeginScrollView(inRect, ref scrollPosition, scrollRect);

            Listing_Standard listingStandard = new Listing_Standard();
            listingStandard.Begin(scrollRect);

            listingStandard.CheckboxLabeled("Force.Settings.UsePsycastStat".Translate(),
                ref Force_ModSettings.usePsycastStat,
                "Force.Settings.UsePsycastStatDesc".Translate());

            if (!Force_ModSettings.usePsycastStat)
            {
                listingStandard.Label("Force.Settings.OffsetMultiplier".Translate(Force_ModSettings.offSetMultiplier));
                Force_ModSettings.offSetMultiplier = listingStandard.Slider(Force_ModSettings.offSetMultiplier, 1f, 10f);
            }

            listingStandard.Label("Force.Settings.ApprenticeCapacity".Translate(Force_ModSettings.apprenticeCapacity));
            Force_ModSettings.apprenticeCapacity = (int)listingStandard.Slider(Force_ModSettings.apprenticeCapacity, 1, 10);

            listingStandard.Label("Force.Settings.ForceXPMultiplier".Translate(Force_ModSettings.forceXpMultiplier));
            Force_ModSettings.forceXpMultiplier = (int)listingStandard.Slider(Force_ModSettings.forceXpMultiplier, 1, 10);

            listingStandard.CheckboxLabeled("Force.Settings.ApprenticeRankup".Translate(),
                ref Force_ModSettings.rankUpApprentice,
                "Force.Settings.ApprenticeRankupDesc".Translate());

            if (Force_ModSettings.rankUpApprentice)
            {
                listingStandard.CheckboxLabeled("Force.Settings.MasterRankup".Translate(),
                    ref Force_ModSettings.rankUpMaster,
                    "Force.Settings.MasterRankupDesc".Translate());

                if (Force_ModSettings.rankUpMaster)
                {
                    listingStandard.Label("Force.Settings.RequiredApprentices".Translate(Force_ModSettings.requiredGraduatedApprentices));
                    Force_ModSettings.requiredGraduatedApprentices = (int)listingStandard.Slider(Force_ModSettings.requiredGraduatedApprentices, 1, 10);

                    listingStandard.Label("Force.Settings.RequiredPsycast".Translate(Force_ModSettings.requiredforceLevel));
                    Force_ModSettings.requiredforceLevel = (int)listingStandard.Slider(Force_ModSettings.requiredforceLevel, 1, 100);
                }
            }

            listingStandard.CheckboxLabeled("Force.Settings.DarksideVisuals".Translate(),
                ref Force_ModSettings.darksideVisuals,
                "Force.Settings.DarksideVisualsDesc".Translate());

            listingStandard.CheckboxLabeled("Force.Settings.HardMode".Translate(),
                ref Force_ModSettings.forceUsageHardMode,
                "Force.Settings.HardModeDesc".Translate());

            if (ModsConfig.RoyaltyActive)
            {
                listingStandard.CheckboxLabeled("Force.Settings.TitleRequirements".Translate(),
   ref Force_ModSettings.forceTitleRequirements,
   "Force.Settings.TitleRequirements".Translate());
            }


            listingStandard.Gap();
            if (listingStandard.ButtonText("Force.Settings.ResetToDefault".Translate()))
            {
                ResetToDefaultValues();
            }

            listingStandard.End();
            Widgets.EndScrollView();
        }

        private void DrawAbilitiesSettings(Rect inRect)
        {
            var allAbilities = DefDatabase<AbilityDef>.AllDefsListForReading
                .Where(ability => ability.comps?.Any(comp => comp.compClass == typeof(CompAbilityEffect_ForcePower)) == true)
                .ToList();

            var abilityGroups = new Dictionary<string, List<AbilityDef>>();
            foreach (var abilityDef in allAbilities)
            {
                string modName = abilityDef.modContentPack?.Name ?? "Vanilla";

                if (!abilityGroups.ContainsKey(modName))
                {
                    abilityGroups[modName] = new List<AbilityDef>();
                }
                abilityGroups[modName].Add(abilityDef);
            }

            Rect enableAllButtonRect = new Rect(inRect.x, inRect.y, 120f, 30f);
            Rect disableAllButtonRect = new Rect(inRect.x + 130f, inRect.y, 120f, 30f);

            if (Widgets.ButtonText(enableAllButtonRect, "Force.Settings.EnableAll".Translate()))
            {
                foreach (var group in abilityGroups)
                {
                    foreach (var abilityDef in group.Value)
                    {
                        Force_ModSettings.EnableAbility(abilityDef);
                    }
                }
            }

            if (Widgets.ButtonText(disableAllButtonRect, "Force.Settings.DisableAll".Translate()))
            {
                foreach (var group in abilityGroups)
                {
                    foreach (var abilityDef in group.Value)
                    {
                        Force_ModSettings.DisableAbility(abilityDef);
                    }
                }
            }

            float scrollViewHeight = CalculateScrollViewHeight(abilityGroups, inRect.width);
            Rect viewRect = new Rect(0f, 0f, inRect.width - 16f, scrollViewHeight);

            Rect outRect = new Rect(inRect.x, inRect.y + 36f, inRect.width, inRect.height - 36f);
            Widgets.BeginScrollView(outRect, ref abilitySettingsScrollPosition, viewRect);

            float y = 0f;
            foreach (var group in abilityGroups.OrderBy(g => g.Key))
            {
                Rect headerRect = new Rect(0f, y, viewRect.width, 40f);
                Widgets.DrawBoxSolid(headerRect, new Color(0.2f, 0.2f, 0.2f, 0.6f));
                bool isExpanded = modExpandedStates.TryGetValue(group.Key, out bool expanded) && expanded;

                if (Widgets.ButtonText(new Rect(headerRect.x + 5f, headerRect.y + 5f, 30f, 30f), isExpanded ? "▼" : "▶"))
                {
                    modExpandedStates[group.Key] = !isExpanded;
                }

                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(headerRect.x + 40f, headerRect.y + 5f, headerRect.width - 45f, 30f), group.Key);
                Text.Font = GameFont.Small;

                y += 40f;

                if (isExpanded)
                {
                    bool isOddRow = false;

                    foreach (var abilityDef in group.Value.OrderBy(a => a.label))
                    {
                        Rect rowRect = new Rect(0f, y, viewRect.width, 40f);
                        Widgets.DrawBoxSolid(rowRect, isOddRow ? new Color(0.9f, 0.9f, 0.9f, 0.2f) : new Color(0.8f, 0.8f, 0.8f, 0.2f));
                        isOddRow = !isOddRow;

                        Rect iconRect = new Rect(rowRect.x + 5f, rowRect.y + 5f, 30f, 30f);
                        if (abilityDef.uiIcon != null)
                        {
                            GUI.DrawTexture(iconRect, abilityDef.uiIcon);
                        }
                        else
                        {
                            Widgets.DrawBoxSolid(iconRect, new Color(0.5f, 0.5f, 0.5f));
                        }

                        Rect labelRect = new Rect(iconRect.xMax + 10f, rowRect.y, rowRect.width - iconRect.width - 20f, 40f);
                        bool isEnabled = Force_ModSettings.IsAbilityEnabled(abilityDef);
                        bool checkboxValue = isEnabled;

                        Widgets.CheckboxLabeled(labelRect, abilityDef.label ?? abilityDef.defName, ref checkboxValue);

                        if (checkboxValue && !isEnabled)
                        {
                            Force_ModSettings.EnableAbility(abilityDef);
                        }
                        else if (!checkboxValue && isEnabled)
                        {
                            Force_ModSettings.DisableAbility(abilityDef);
                        }

                        y += 40f;
                    }
                }

                y += 10f;
            }

            Widgets.EndScrollView();
        }

        private float CalculateScrollViewHeight(Dictionary<string, List<AbilityDef>> abilityGroups, float viewWidth)
        {
            float height = 0f;
            height += 40f * abilityGroups.Count;

            foreach (var group in abilityGroups)
            {
                if (modExpandedStates.TryGetValue(group.Key, out bool isExpanded) && isExpanded)
                {
                    height += 40f * group.Value.Count;
                }
            }

            return Mathf.Max(height, 400f);
        }

        private void ResetToDefaultValues()
        {
            Force_ModSettings.usePsycastStat = false;
            Force_ModSettings.offSetMultiplier = 3f;
            Force_ModSettings.apprenticeCapacity = 1;
            Force_ModSettings.rankUpMaster = false;
            Force_ModSettings.rankUpApprentice = false;
            Force_ModSettings.requiredGraduatedApprentices = 1;
            Force_ModSettings.requiredforceLevel = 5;
            Force_ModSettings.forceUsageHardMode = true;
            Force_ModSettings.disabledAbilityHashes.Clear();
        }

        public override string SettingsCategory()
        {
            return "Force.Settings.ModName".Translate();
        }
    }
}