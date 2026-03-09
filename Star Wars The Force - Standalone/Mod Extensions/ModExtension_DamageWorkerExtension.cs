using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace TheForce_Standalone.Mod_Extensions
{
    internal class ModExtension_DamageWorkerExtension : DefModExtension
    {
        public List<DamageBonusDef> damageBonuses;
        public bool stackBonuses = false;
        public bool logDamageCalculations = false;
    }

    public struct DamageBonusDef
    {
        public List<PawnKindDef> targetPawnKinds;
        public List<XenotypeDef> targetXenotypes;
        public List<FactionDef> targetFactions;
        public List<ThingDef> targetRaces;
        public bool targetMechanoids;
        public bool targetAnomalyEntities;
        public bool targetAnimals;
        public List<HediffDef> targetHediffs;
        public bool targetHediffsAny;
        public List<GeneDef> targetGenes;
        public bool targetGenesAny;
        public float damageMultiplier;
        public float flatDamageBonus;

        public bool HasAnyTargets()
        {
            return (targetPawnKinds != null && targetPawnKinds.Any()) ||
                   (targetXenotypes != null && targetXenotypes.Any()) ||
                   (targetFactions != null && targetFactions.Any()) ||
                   (targetRaces != null && targetRaces.Any()) ||
                   (targetHediffs != null && targetHediffs.Any()) ||
                   (targetGenes != null && targetGenes.Any()) ||
                   targetHediffsAny ||
                   targetGenesAny ||
                   targetMechanoids ||
                   targetAnomalyEntities ||
                   targetAnimals;
        }
    }
}
