using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TheForce_Standalone.Generic
{
    public class CompAbilityEffect_Telepathy : CompAbilityEffect
    {
        private CompProperties_AbilityTelepathy TelepathyProps => (CompProperties_AbilityTelepathy)props;

        private float GetCurrentRange(Pawn pawn)
        {
            float baseRange = TelepathyProps.baseRange;
            float sensitivity = pawn.GetStatValue(StatDefOf.PsychicSensitivity);
            return baseRange * sensitivity;
        }

        private List<FloatMenuOption> BuildContactOptions(Pawn caster)
        {
            var options = new List<FloatMenuOption>();
            if (caster.Map?.Parent == null)
                return options;

            float range = GetCurrentRange(caster);
            int pawnTile = caster.Map.Tile;

            var factionMinDist = new Dictionary<Faction, float>();

            List<WorldObject> worldObjects = Find.WorldObjects.AllWorldObjects;
            for (int i = 0; i < worldObjects.Count; i++)
            {
                WorldObject obj = worldObjects[i];
                if (obj?.Faction == null) continue;
                if (!IsSettlementOrSite(obj)) continue;

                Faction faction = obj.Faction;
                if (faction.temporary || faction.IsPlayer || faction.defeated)
                    continue;

                float dist = Find.WorldGrid.ApproxDistanceInTiles(pawnTile, obj.Tile);
                if (dist <= range)
                {
                    if (!factionMinDist.ContainsKey(faction) || dist < factionMinDist[faction])
                        factionMinDist[faction] = dist;
                }
            }

            foreach (var reachableFaction in factionMinDist)
            {
                Faction faction = reachableFaction.Key;
                float dist = reachableFaction.Value;
                string label = $"{faction.GetCallLabel()} (Distance: {dist:F0} tiles)";
                options.Add(new FloatMenuOption(label, delegate
                {
                    faction.TryOpenComms(caster);
                    PlayerKnowledgeDatabase.KnowledgeDemonstrated(ConceptDefOf.OpeningComms, KnowledgeAmount.Total);
                }));
            }

            var passingShips = caster.Map.passingShipManager.passingShips.OfType<PassingShip>().ToList();
            for (int i = 0; i < passingShips.Count; i++)
            {
                PassingShip ship = passingShips[i];
                string label = ship.GetCallLabel();
                if (ship is TradeShip tradeShip)
                    label = $"{tradeShip.name} ({tradeShip.TraderKind.label})";

                options.Add(new FloatMenuOption(label, delegate
                {
                    ship.TryOpenComms(caster);
                    PlayerKnowledgeDatabase.KnowledgeDemonstrated(ConceptDefOf.OpeningComms, KnowledgeAmount.Total);
                }));
            }

            return options;
        }

        private bool IsSettlementOrSite(WorldObject worldObject)
        {
            return worldObject is Settlement ||
                   worldObject is Site ||
                   worldObject is MapParent;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn caster = parent.pawn;

            FloatMenuOption failureReason = GetFailureReason(caster);
            if (failureReason != null)
            {
                Messages.Message(failureReason.Label, caster, MessageTypeDefOf.RejectInput);
                return;
            }

            List<FloatMenuOption> options = BuildContactOptions(caster);
            if (options.Any())
                Find.WindowStack.Add(new FloatMenu(options));
        }

        private FloatMenuOption GetFailureReason(Pawn caster)
        {
            if (!BuildContactOptions(caster).Any())
                return new FloatMenuOption("CannotUseReason".Translate("NoCommsTarget".Translate()), null);

            return null;
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (!base.Valid(target, throwMessages))
                return false;

            if (!BuildContactOptions(parent.pawn).Any())
            {
                if (throwMessages)
                    Messages.Message("CannotUseReason".Translate("NoCommsTarget".Translate()), parent.pawn, MessageTypeDefOf.RejectInput);
                return false;
            }

            return true;
        }

        public override string ExtraTooltipPart()
        {
            if (parent.pawn != null)
            {
                float range = GetCurrentRange(parent.pawn);
                float baseRange = TelepathyProps.baseRange;
                float sensitivity = parent.pawn.GetStatValue(StatDefOf.PsychicSensitivity);

                return $"Telepathy Range: {range:F0} world tiles\n" +
                       $"(Base: {baseRange} × Sensitivity: {sensitivity:F2})\n\n" +
                       $"• Factions: Must have a settlement/site within range\n";
            }
            return base.ExtraTooltipPart();
        }
    }

    public class CompProperties_AbilityTelepathy : CompProperties_AbilityEffect
    {
        public float baseRange = 25f;

        public CompProperties_AbilityTelepathy()
        {
            compClass = typeof(CompAbilityEffect_Telepathy);
        }
    }
}