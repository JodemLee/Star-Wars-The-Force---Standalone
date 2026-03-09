using RimWorld;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Misc
{
    internal class Alert_PursuingFaction : Alert_Scenario
    {
        public int raidTick;
        public FactionDef pursuingFaction;

        private bool Red => Find.TickManager.TicksGame > this.raidTick - 60000;
        private bool Critical => Find.TickManager.TicksGame > this.raidTick;

        public override AlertReport GetReport() => AlertReport.Active;

        public override string GetLabel()
        {
            string factionName = pursuingFaction?.label ?? "Unknown Faction";

            return this.Critical
                ? (string)"Force__AlertPursuingThreatCritical".Translate(factionName)
                : (string)("Force__AlertPursuingThreat".Translate(factionName) + ": " +
                           (this.raidTick - Find.TickManager.TicksGame).ToStringTicksToPeriod(false,
                               canUseDecimals: false));
        }

        public override TaggedString GetExplanation()
        {
            string factionName = pursuingFaction?.label ?? "Unknown Faction";
            return this.Critical ?
                "Force__AlertPursuingThreatCriticalDesc".Translate(factionName) :
                "Force__AlertPursuingThreatDesc".Translate(factionName);
        }

        protected override Color BGColor => pursuingFaction.DefaultColor;
        }
    }
