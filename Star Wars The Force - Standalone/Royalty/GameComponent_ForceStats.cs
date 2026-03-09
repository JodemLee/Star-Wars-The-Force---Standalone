using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Alignment;
using TheForce_Standalone.Generic;
using TheForce_Standalone.Mod_Extensions;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Royalty
{
    public class GameComponent_ForceStats : GameComponent
    {
        private int tickCounter = 0;
        private const int CHECK_INTERVAL = 2500;
        private int lastRaidTick = -1;
        private const int COOLDOWN_TICKS = 7 * 60000;

        // New fields for fallen title tracking
        private Dictionary<Pawn, int> fallenTitleWarnings = new Dictionary<Pawn, int>();
        private const int WARNING_COOLDOWN_TICKS = 6 * 2500; // 6 in-game hours
        private const int FALLEN_TITLE_CHECK_INTERVAL = 5000; // Check every 5 seconds game time

        private Dictionary<Faction, int> cachedFactionLimits;
        private int lastFactionCacheUpdate = -1;

        public GameComponent_ForceStats(Game game) { }

        public override void GameComponentTick()
        {
            tickCounter++;

            // Check for excessive force usage raids
            if (tickCounter % CHECK_INTERVAL == 0)
            {
                CheckExcessiveForceUsage();
            }

            // Check for fallen titles (every 5 seconds)
            if (tickCounter % FALLEN_TITLE_CHECK_INTERVAL == 0)
            {
                CheckFallenTitles();
            }
        }

        private void CheckExcessiveForceUsage()
        {
            if (!ModsConfig.RoyaltyActive || !Force_ModSettings.forceTitleRequirements)
                return;

            if (IsOnCooldown())
                return;

            var currentMap = Find.CurrentMap;
            if (currentMap == null) return;

            var forceUsers = currentMap.mapPawns.FreeColonistsAndPrisonersSpawned
                .Where(pawn => pawn.IsValidForceUser())
                .Select(pawn => new
                {
                    Pawn = pawn,
                    AbilityUsage = pawn.TryGetComp<CompClass_ForceUser>()?.Abilities?.forceAbilityUsage ?? 0
                })
                .Where(x => x.AbilityUsage > 0)
                .OrderByDescending(x => x.AbilityUsage)
                .ToList();

            if (forceUsers.Count == 0) return;

            var factionLimits = GetFactionLimits();
            if (factionLimits.Count == 0) return;

            foreach (var forceUser in forceUsers)
            {
                var threateningFactions = factionLimits
                    .Where(kv => forceUser.AbilityUsage > kv.Value)
                    .Select(kv => kv.Key)
                    .ToList();

                if (threateningFactions.Count > 0)
                {
                    var hostileFactions = threateningFactions
                        .Where(f => f.HostileTo(Faction.OfPlayer))
                        .ToList();

                    var targetFaction = (hostileFactions.Count > 0 ? hostileFactions : threateningFactions).RandomElement();
                    int factionLimit = factionLimits[targetFaction];

                    if (SendRaid(forceUser.Pawn, forceUser.AbilityUsage, targetFaction, factionLimit, currentMap))
                    {
                        lastRaidTick = Find.TickManager.TicksGame;
                        break;
                    }
                }
            }
        }

        private void CheckFallenTitles()
        {
            if (!ModsConfig.RoyaltyActive || !Force_ModSettings.forceTitleRequirements)
                return;

            var currentMap = Find.CurrentMap;
            if (currentMap == null) return;

            var forceUsers = currentMap.mapPawns.FreeColonistsAndPrisonersSpawned
                .Where(pawn => pawn.IsValidForceUser() && pawn.royalty != null)
                .ToList();

            foreach (var pawn in forceUsers)
            {
                var alignment = pawn.TryGetComp<CompClass_ForceUser>()?.Alignment;
                if (alignment == null) continue;

                // Check if pawn has any titles that are now invalid due to alignment
                bool hasFallen = alignment.FallenTitleCheck(pawn);

                if (hasFallen)
                {
                    HandleFallenTitleProcess(pawn);
                }
                else
                {
                    // Remove from warnings if they've remedied the situation
                    if (fallenTitleWarnings.ContainsKey(pawn))
                    {
                        fallenTitleWarnings.Remove(pawn);
                    }
                }
            }
        }

        private void HandleFallenTitleProcess(Pawn pawn)
        {
            int currentTick = Find.TickManager.TicksGame;

            // Check if this pawn has already been warned
            if (fallenTitleWarnings.TryGetValue(pawn, out int warningTick))
            {
                // Check if warning period has expired
                if (currentTick - warningTick >= WARNING_COOLDOWN_TICKS)
                {
                    // Time's up - process fallen title consequences
                    ProcessFallenTitleConsequences(pawn);
                    fallenTitleWarnings.Remove(pawn);
                }
                // If still in warning period, do nothing (waiting for them to fix alignment)
            }
            else
            {
                // First time detection - send warning
                SendFallenTitleWarning(pawn);
                fallenTitleWarnings[pawn] = currentTick;
            }
        }

        private void SendFallenTitleWarning(Pawn pawn)
        {
            var alignment = pawn.TryGetComp<CompClass_ForceUser>()?.Alignment;
            if (alignment == null) return;

            // Find which titles are causing the issue
            var problematicTitles = pawn.royalty.AllTitlesForReading
                .Where(title =>
                {
                    var titleExtension = title.def.GetModExtension<ModExtension_TitleAlignment>();
                    if (titleExtension == null) return false;

                    return (titleExtension.maxDarkSideAllowed >= 0 &&
                           alignment.DarkSideAttunement > titleExtension.maxDarkSideAllowed) ||
                           (titleExtension.maxLightSideAllowed >= 0 &&
                           alignment.LightSideAttunement > titleExtension.maxLightSideAllowed);
                })
                .ToList();

            if (problematicTitles.Count == 0) return;

            string titleNames = string.Join(", ", problematicTitles.Select(t => t.def.LabelCap));
            string factionNames = string.Join(", ", problematicTitles.Select(t => t.faction.Name).Distinct());

            string messageKey = alignment.DarkSideAttunement > alignment.LightSideAttunement
                ? "Force_FallenTitle_Warning_Dark"
                : "Force_FallenTitle_Warning_Light";

            Messages.Message(messageKey.Translate(
                pawn.Name.ToStringShort,
                titleNames,
                factionNames,
                WARNING_COOLDOWN_TICKS.ToStringTicksToPeriod()
            ), pawn, MessageTypeDefOf.ThreatBig);
        }

        private void ProcessFallenTitleConsequences(Pawn pawn)
        {
            var alignment = pawn.TryGetComp<CompClass_ForceUser>()?.Alignment;
            if (alignment == null) return;

            var problematicTitles = pawn.royalty.AllTitlesForReading
                .Where(title =>
                {
                    var titleExtension = title.def.GetModExtension<ModExtension_TitleAlignment>();
                    if (titleExtension == null) return false;

                    return (titleExtension.maxDarkSideAllowed >= 0 &&
                           alignment.DarkSideAttunement > titleExtension.maxDarkSideAllowed) ||
                           (titleExtension.maxLightSideAllowed >= 0 &&
                           alignment.LightSideAttunement > titleExtension.maxLightSideAllowed);
                })
                .ToList();

            if (problematicTitles.Count == 0) return;
            var titlesByFaction = problematicTitles.GroupBy(t => t.faction);
            foreach (var factionGroup in titlesByFaction)
            {
                var faction = factionGroup.Key;
                var factionTitles = factionGroup.ToList();

                var factionExt = faction.def.GetModExtension<ModExtension_FactionExtension>();
                SendFallenTitleRaid(pawn, faction, factionExt, factionTitles);

                string titleNames = string.Join(", ", factionTitles.Select(t => t.def.LabelCap));
                Messages.Message("Force_FallenTitle_Consequences".Translate(
                    pawn.Name.ToStringShort,
                    titleNames,
                    faction.Name
                ), MessageTypeDefOf.NegativeEvent);
            }
        }

        private void SendFallenTitleRaid(Pawn fallenPawn, Faction raidingFaction,
    ModExtension_FactionExtension factionExt, List<RoyalTitle> lostTitles)
        {
            var currentMap = Find.CurrentMap;
            if (currentMap == null || raidingFaction == null || !raidingFaction.def.humanlikeFaction)
                return;

            try
            {
                Faction temporaryFaction = CreateTemporaryHostileFaction(raidingFaction);
                if (temporaryFaction == null)
                    return;

                var parms = new IncidentParms
                {
                    forced = true,
                    target = currentMap,
                    points = CalculateRaidPoints(temporaryFaction, currentMap) * 1.5f,
                    faction = temporaryFaction, // Use the temporary faction
                    generateFightersOnly = true,
                    raidStrategy = RaidStrategyDefOf.ImmediateAttack
                };

                parms.pawnGroupKind = factionExt?.investigationGroupKindDef ?? PawnGroupKindDefOf.Combat;

                PawnsArrivalModeDef arrivalMode = null;
                if (arrivalMode == null || !arrivalMode.Worker.CanUseWith(parms))
                {
                    arrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
                }
                parms.raidArrivalMode = arrivalMode;

                IncidentDef incidentDef = temporaryFaction.HostileTo(Faction.OfPlayer)
                    ? IncidentDefOf.RaidEnemy
                    : IncidentDefOf.RaidFriendly;

                bool success = incidentDef.Worker.TryExecute(parms);

                if (success)
                {
                    Log.Message($"Sent fallen title raid from {temporaryFaction.Name} against {fallenPawn.Name}");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to send fallen title raid: {ex.Message}");
            }
        }

        private Faction CreateTemporaryHostileFaction(Faction originalFaction)
        {
            try
            {
                FactionDef factionDef = originalFaction.def;

                if (factionDef == null) return null;
                bool? hidden = true;
                FactionGeneratorParms parms = new FactionGeneratorParms(factionDef, default(IdeoGenerationParms), hidden);
                parms.ideoGenerationParms = new IdeoGenerationParms(parms.factionDef, forceNoExpansionIdeo: false, disallowedPrecepts: null);

                List<FactionRelation> relations = new List<FactionRelation>();
                foreach (Faction existingFaction in Find.FactionManager.AllFactionsListForReading)
                {
                    if (existingFaction == Faction.OfPlayer)
                    {
                        relations.Add(new FactionRelation
                        {
                            other = existingFaction,
                            kind = FactionRelationKind.Hostile
                        });
                    }
                    else if (!existingFaction.def.PermanentlyHostileTo(parms.factionDef))
                    {
                        relations.Add(new FactionRelation
                        {
                            other = existingFaction,
                            kind = FactionRelationKind.Neutral
                        });
                    }
                }

                Faction faction = FactionGenerator.NewGeneratedFactionWithRelations(parms, relations);
                faction.temporary = true;

                var factionExt = originalFaction.def.GetModExtension<ModExtension_FactionExtension>();
                if (factionExt != null && !string.IsNullOrEmpty(factionExt.tempFactionName))
                {
                    faction.Name = factionExt.tempFactionName;
                }
                else
                {
                    faction.Name = "Force_TemporaryFaction".Translate(originalFaction.Name);
                }

                Find.FactionManager.Add(faction);
                return faction;
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to create temporary faction: {ex.Message}");
                return null;
            }
        }

        private Dictionary<Faction, int> GetFactionLimits()
        {
            if (cachedFactionLimits == null ||
                Find.TickManager.TicksGame - lastFactionCacheUpdate > 60000)
            {
                cachedFactionLimits = new Dictionary<Faction, int>();

                foreach (var faction in Find.FactionManager.AllFactions)
                {
                    var ext = faction.def.GetModExtension<ModExtension_FactionExtension>();
                    if (ext != null && ext.forcePowerLimit > 0)
                    {
                        cachedFactionLimits[faction] = ext.forcePowerLimit;
                    }
                }

                lastFactionCacheUpdate = Find.TickManager.TicksGame;
            }

            return cachedFactionLimits;
        }

        private bool IsOnCooldown()
        {
            return lastRaidTick > 0 &&
                   Find.TickManager.TicksGame - lastRaidTick < COOLDOWN_TICKS;
        }

        private bool SendRaid(Pawn forceUser, int abilityUsage, Faction originalFaction, int factionLimit, Map map)
        {
            if (originalFaction == null || !originalFaction.def.humanlikeFaction)
                return false;

            try
            {
                Faction temporaryFaction = CreateTemporaryHostileFaction(originalFaction);
                if (temporaryFaction == null)
                    return false;

                var parms = new IncidentParms
                {
                    forced = true,
                    target = map,
                    points = CalculateRaidPoints(temporaryFaction, map),
                    faction = temporaryFaction,
                    generateFightersOnly = true,
                    raidStrategy = RaidStrategyDefOf.ImmediateAttack
                };

                var factionExt = originalFaction.def.GetModExtension<ModExtension_FactionExtension>();
                parms.pawnGroupKind = factionExt?.investigationGroupKindDef ?? PawnGroupKindDefOf.Combat;

                // Choose arrival mode
                PawnsArrivalModeDef arrivalMode = null;
                if (arrivalMode == null || !arrivalMode.Worker.CanUseWith(parms))
                {
                    arrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
                }
                parms.raidArrivalMode = arrivalMode;

                IncidentDef incidentDef = IncidentDefOf.RaidEnemy;

                bool success = incidentDef.Worker.TryExecute(parms);

                if (success)
                {
                    Messages.Message($"Force_ExcessivePower_Raid".Translate(
                        forceUser.Name.ToStringShort,
                        abilityUsage,
                        factionLimit,
                        originalFaction.Name // Show original faction name in message
                    ), MessageTypeDefOf.ThreatBig);
                }

                return success;
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to send excessive power raid: {ex.Message}");
                return false;
            }
        }

        private float CalculateRaidPoints(Faction faction, Map map)
        {
            float points = StorytellerUtility.DefaultThreatPointsNow(map);

            if (faction != null)
            {
                float minPoints = faction.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat);
                points = Mathf.Max(points, minPoints);
            }

            return points;
        }

        private PawnGroupKindDef GetRandomCombatPawnGroupKind(Faction faction, RaidStrategyDef raidStrategy)
        {
            if (faction?.def?.pawnGroupMakers != null)
            {
                var combatGroups = faction.def.pawnGroupMakers
                    .Where(maker => maker.kindDef == PawnGroupKindDefOf.Combat)
                    .Select(maker => maker.kindDef)
                    .Distinct()
                    .ToList();

                if (combatGroups.Count > 0)
                {
                    return combatGroups.RandomElement();
                }
            }

            return PawnGroupKindDefOf.Combat;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref tickCounter, "tickCounter", 0);
            Scribe_Values.Look(ref lastRaidTick, "lastRaidTick", -300000);
            Scribe_Collections.Look(ref fallenTitleWarnings, "fallenTitleWarnings", LookMode.Reference, LookMode.Value, ref pawnKeys, ref intValues);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                cachedFactionLimits = null;
                lastFactionCacheUpdate = -1;

                if (fallenTitleWarnings != null)
                {
                    fallenTitleWarnings = fallenTitleWarnings
                        .Where(kv => kv.Key != null && !kv.Key.Destroyed)
                        .ToDictionary(kv => kv.Key, kv => kv.Value);
                }
                else
                {
                    fallenTitleWarnings = new Dictionary<Pawn, int>();
                }
            }
        }

        private List<Pawn> pawnKeys;
        private List<int> intValues;
    }
}