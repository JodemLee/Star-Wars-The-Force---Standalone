using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Misc
{
    internal class ScenPart_PursuingFaction : ScenPart
    {
        // Add faction field
        private FactionDef pursuingFaction;

        private bool onStartMap = true;
        private Dictionary<Map, int> mapWarningTimers = new Dictionary<Map, int>();
        private Dictionary<Map, int> mapRaidTimers = new Dictionary<Map, int>();
        private bool questCompleted;

        private const int InitialWarningDelay = 2700;
        private const int InitialRaidDelay = 30000;
        private static IntRange WarningDelayRange = new IntRange(840000, 960000);
        private static IntRange RaidDelayRange = new IntRange(1080000, 2100000);
        private const int TickInterval = 2500;
        private const int SecondRaidDelay = 30000;

        private Map cachedAlertMap;
        private Alert_PursuingFaction alertCached;
        private List<Map> tmpWarningKeys;
        private List<int> tmpWarningValues;
        private List<Map> tmpRaidKeys;
        private List<int> tmpRaidValues;
        private List<Map> tmpMaps = new List<Map>();

        private FactionDef PursuingFactionDef => pursuingFaction ?? FactionDefOf.Mechanoid;

        public ScenPart_PursuingFaction()
        {

        }

        private Alert_PursuingFaction AlertCached
        {
            get
            {
                if (Disabled)
                {
                    return null;
                }
                if (cachedAlertMap != Find.CurrentMap)
                {
                    alertCached = null;
                }
                if (alertCached != null && Find.TickManager.TicksGame > TimerIntervalTick(alertCached.raidTick + SecondRaidDelay))
                {
                    alertCached = null;
                }
                if (alertCached != null)
                {
                    return alertCached;
                }
                if (mapWarningTimers.TryGetValue(Find.CurrentMap, out var value) && Find.TickManager.TicksGame > TimerIntervalTick(value) && mapRaidTimers.TryGetValue(Find.CurrentMap, out var value2) && Find.TickManager.TicksGame < TimerIntervalTick(value2 + SecondRaidDelay))
                {
                    alertCached = new Alert_PursuingFaction()
                    {
                        raidTick = mapRaidTimers[Find.CurrentMap],
                        pursuingFaction = this.pursuingFaction
                    };
                    cachedAlertMap = Find.CurrentMap;
                }
                return alertCached;
            }
        }

        private bool Disabled => questCompleted;

        public override bool OverrideDangerMusic => onStartMap;

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Defs.Look(ref pursuingFaction, "pursuingFaction");

            if (Scribe.mode == LoadSaveMode.Saving)
            {
                foreach (Map item in mapWarningTimers.Keys.ToList())
                {
                    if (item?.Parent == null || item.Parent.Destroyed)
                    {
                        mapWarningTimers.Remove(item);
                        mapRaidTimers.Remove(item);
                    }
                }
            }
            Scribe_Values.Look(ref onStartMap, "initialMap", defaultValue: false);
            Scribe_Collections.Look(ref mapWarningTimers, "mapWarningTimers", LookMode.Reference, LookMode.Value, ref tmpWarningKeys, ref tmpWarningValues);
            Scribe_Collections.Look(ref mapRaidTimers, "mapRaidTimers", LookMode.Reference, LookMode.Value, ref tmpRaidKeys, ref tmpRaidValues);
            Scribe_Values.Look(ref questCompleted, "questCompleted", defaultValue: false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (mapWarningTimers == null)
                {
                    mapWarningTimers = new Dictionary<Map, int>();
                }
                if (mapRaidTimers == null)
                {
                    mapRaidTimers = new Dictionary<Map, int>();
                }
                if (pursuingFaction == null)
                {
                    pursuingFaction = FactionDefOf.Mechanoid;
                }
            }
        }

        public void SetPursuingFaction(FactionDef factionDef)
        {
            pursuingFaction = factionDef;
        }

        public FactionDef GetPursuingFaction()
        {
            return pursuingFaction;
        }

        public override void PostWorldGenerate()
        {
            onStartMap = true;
            mapWarningTimers.Clear();
            mapRaidTimers.Clear();
        }

        public override void PostMapGenerate(Map map)
        {
            if (onStartMap)
            {
                StartTimers(map);
                onStartMap = false;
                return;
            }

            if (map.IsPocketMap)
            {
                Log.Message("This is a pocket map");
                return;
            }
            StartTimers(map);
        }



        public override void MapRemoved(Map map)
        {
            if (mapWarningTimers.Remove(map))
            {
                mapRaidTimers.Remove(map);
                onStartMap = false;
            }
        }

        private int TimerIntervalTick(int timer)
        {
            return (timer + TickInterval - 1) / TickInterval * TickInterval;
        }

        public override void Tick()
        {
            if (Find.TickManager.TicksGame % TickInterval != 0)
            {
                return;
            }
            tmpMaps.Clear();
            tmpMaps.AddRange(mapWarningTimers.Keys);
            foreach (Map tmpMap in tmpMaps)
            {
                Log.Message("Checking a map");

                var factionToFind = Find.FactionManager.FirstFactionOfDef(PursuingFactionDef);
                if (Disabled || factionToFind is { defeated: true })
                {
                    Log.Message("Faction has been defeated");
                    mapWarningTimers.Remove(tmpMap);
                    mapRaidTimers.Remove(tmpMap);
                    continue;
                }

                if (Find.TickManager.TicksGame == TimerIntervalTick(mapWarningTimers[tmpMap]))
                {
                    Find.LetterStack.ReceiveLetter(
                        "Force__LetterLabelPursuingThreat".Translate(pursuingFaction.label),
                        "Force__LetterTextPursuingThreat".Translate(pursuingFaction.label),
                        LetterDefOf.ThreatSmall);
                }
                if (Find.TickManager.TicksGame == TimerIntervalTick(mapRaidTimers[tmpMap]))
                {
                    FireRaid_NewTemp(tmpMap, 1.5f, 2000f);
                }
                if (Find.TickManager.TicksGame == TimerIntervalTick(mapRaidTimers[tmpMap] + SecondRaidDelay))
                {
                    FireRaid_NewTemp(tmpMap, 2f, 8000f);
                }
            }
        }

        private void StartTimers(Map map)
        {
            if (map.generatorDef != MapGeneratorDefOf.Mechhive)
            {
                if (onStartMap)
                {
                    mapWarningTimers[map] = Find.TickManager.TicksGame + InitialWarningDelay;
                    mapRaidTimers[map] = Find.TickManager.TicksGame + InitialRaidDelay;
                }
                else
                {
                    mapWarningTimers[map] = Find.TickManager.TicksGame + WarningDelayRange.RandomInRange;
                    mapRaidTimers[map] = Find.TickManager.TicksGame + RaidDelayRange.RandomInRange;
                }
            }
        }

        public void Notify_QuestCompleted()
        {
            questCompleted = true;
        }

        private void FireRaid_NewTemp(Map map, float pointsMultiplier, float minPoints)
        {
            IncidentParms incidentParms = new IncidentParms();
            incidentParms.forced = true;
            incidentParms.target = map;
            incidentParms.points = Mathf.Max(minPoints, StorytellerUtility.DefaultThreatPointsNow(map) * pointsMultiplier);
            incidentParms.faction = Find.FactionManager.FirstFactionOfDef(PursuingFactionDef);
            incidentParms.raidArrivalMode = PawnsArrivalModeDefOf.RandomDrop;
            incidentParms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
            IncidentDefOf.RaidEnemy.Worker.TryExecute(incidentParms);
        }

        public override IEnumerable<Alert> GetAlerts()
        {
            Map currentMap = Find.CurrentMap;
            if (currentMap != null && currentMap.IsPlayerHome && AlertCached != null)
            {
                yield return AlertCached;
            }
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            Rect scenPartRect = listing.GetScenPartRect(this, ScenPart.RowHeight * 2f);

            Rect buttonRect = new Rect(scenPartRect.x, scenPartRect.y, scenPartRect.width, ScenPart.RowHeight);
            string buttonLabel = pursuingFaction?.LabelCap ?? "Select pursuing faction";

            if (Widgets.ButtonText(buttonRect, buttonLabel))
            {
                List<FloatMenuOption> factionOptions = new List<FloatMenuOption>();

                factionOptions.Add(new FloatMenuOption("None", () => pursuingFaction = null));

                foreach (FactionDef factionDef in DefDatabase<FactionDef>.AllDefs)
                {
                    if (factionDef.CanEverBeNonHostile && !factionDef.isPlayer)
                    {
                        factionOptions.Add(new FloatMenuOption(factionDef.LabelCap, () =>
                        {
                            pursuingFaction = factionDef;
                        }));
                    }
                }

                if (!factionOptions.Any(opt => opt.Label == FactionDefOf.Mechanoid.LabelCap))
                {
                    factionOptions.Add(new FloatMenuOption(FactionDefOf.Mechanoid.LabelCap, () =>
                    {
                        pursuingFaction = FactionDefOf.Mechanoid;
                    }));
                }

                Find.WindowStack.Add(new FloatMenu(factionOptions));
            }

            Rect labelRect = new Rect(scenPartRect.x, scenPartRect.y + ScenPart.RowHeight, scenPartRect.width, ScenPart.RowHeight);
            string currentSelection = pursuingFaction != null ?
                $"Currently pursuing: {pursuingFaction.LabelCap}" :
                "No faction selected (will use default)";

            Widgets.Label(labelRect, currentSelection);
        }

        private IEnumerable<FactionDef> PossibleFactions()
        {
            yield return FactionDefOf.Mechanoid;

            foreach (FactionDef factionDef in DefDatabase<FactionDef>.AllDefs)
            {
                if (!factionDef.CanEverBeNonHostile && !factionDef.isPlayer && factionDef != FactionDefOf.Mechanoid)
                {
                    yield return factionDef;
                }
            }
        }
    }
}