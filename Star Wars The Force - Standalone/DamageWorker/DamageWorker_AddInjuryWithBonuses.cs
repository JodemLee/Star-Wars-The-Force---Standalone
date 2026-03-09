using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TheForce_Standalone.DamageWorkers;
using TheForce_Standalone.Mod_Extensions;
using UnityEngine;
using Verse;
using static Verse.DamageWorker;

namespace TheForce_Standalone.DamageWorker
{
    public class DamageWorker_AddInjuryWithBonuses : DamageWorker_AddInjury
    {
        private ModExtension_DamageWorkerExtension cachedExtension;

        private ModExtension_DamageWorkerExtension Extension
        {
            get
            {
                if (cachedExtension == null && def != null)
                {
                    cachedExtension = def.GetModExtension<ModExtension_DamageWorkerExtension>();
                }
                return cachedExtension;
            }
        }

        public override DamageResult Apply(DamageInfo dinfo, Thing thing)
        {
            if (thing is Pawn pawn && Extension?.damageBonuses != null)
            {
                float originalAmount = dinfo.Amount;
                float modifiedAmount = CalculateModifiedDamage(originalAmount, pawn, dinfo);

                if (Mathf.Abs(modifiedAmount - originalAmount) > 0.001f)
                {
                    dinfo.SetAmount(modifiedAmount);

                    if (Extension.logDamageCalculations)
                    {
                        Log.Message($"[TheForce] Modified damage to {pawn.LabelShort}: {originalAmount} -> {modifiedAmount} (x{modifiedAmount / originalAmount:F2})");
                    }
                }
            }

            return base.Apply(dinfo, thing);
        }

        private float CalculateModifiedDamage(float baseDamage, Pawn pawn, DamageInfo dinfo)
        {
            if (Extension?.damageBonuses == null || !Extension.damageBonuses.Any())
                return baseDamage;

            float totalMultiplier = 1f;
            float totalFlatBonus = 0f;
            bool hasMatchingBonus = false;

            foreach (var bonus in Extension.damageBonuses)
            {
                if (!bonus.HasAnyTargets())
                    continue;

                if (MatchesBonusCriteria(pawn, bonus, dinfo))
                {
                    hasMatchingBonus = true;

                    if (Extension.stackBonuses)
                    {
                        totalMultiplier *= bonus.damageMultiplier;
                        totalFlatBonus += bonus.flatDamageBonus;
                    }
                    else
                    {
                        return (baseDamage * bonus.damageMultiplier) + bonus.flatDamageBonus;
                    }
                }
            }

            if (hasMatchingBonus && Extension.stackBonuses)
            {
                return (baseDamage * totalMultiplier) + totalFlatBonus;
            }

            return baseDamage;
        }

        private bool MatchesBonusCriteria(Pawn pawn, DamageBonusDef bonus, DamageInfo dinfo)
        {
            if (bonus.targetPawnKinds != null && bonus.targetPawnKinds.Any())
            {
                if (pawn.kindDef != null && bonus.targetPawnKinds.Contains(pawn.kindDef))
                    return true;
            }

            if (bonus.targetXenotypes != null && bonus.targetXenotypes.Any())
            {
                if (pawn.genes?.Xenotype != null && bonus.targetXenotypes.Contains(pawn.genes.Xenotype))
                    return true;
            }

            if (bonus.targetFactions != null && bonus.targetFactions.Any())
            {
                if (pawn.Faction != null && bonus.targetFactions.Contains(pawn.Faction.def))
                    return true;
            }

            if (bonus.targetRaces != null && bonus.targetRaces.Any())
            {
                if (pawn.def != null && bonus.targetRaces.Contains(pawn.def))
                    return true;
            }

            if (bonus.targetMechanoids && pawn.RaceProps.IsMechanoid)
                return true;

            if (bonus.targetAnomalyEntities && pawn.RaceProps.IsAnomalyEntity)
                return true;

            if (bonus.targetAnimals && pawn.RaceProps.Animal && !pawn.RaceProps.Humanlike)
                return true;

            if (bonus.targetHediffs != null && bonus.targetHediffs.Any())
            {
                if (pawn.health?.hediffSet?.hediffs != null)
                {
                    foreach (var hediff in pawn.health.hediffSet.hediffs)
                    {
                        if (bonus.targetHediffs.Contains(hediff.def))
                            return true;
                    }
                }
            }

            if (bonus.targetHediffsAny && pawn.health?.hediffSet?.hediffs != null && pawn.health.hediffSet.hediffs.Any())
                return true;

            if (bonus.targetGenes != null && bonus.targetGenes.Any())
            {
                if (pawn.genes?.GenesListForReading != null)
                {
                    foreach (var gene in pawn.genes.GenesListForReading)
                    {
                        if (bonus.targetGenes.Contains(gene.def))
                            return true;
                    }
                }
            }

            if (bonus.targetGenesAny && pawn.genes?.GenesListForReading != null && pawn.genes.GenesListForReading.Any())
                return true;

            return false;
        }
    }
}