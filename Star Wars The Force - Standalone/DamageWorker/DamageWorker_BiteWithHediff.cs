using RimWorld;
using Verse;

namespace TheForce_Standalone.DamageWorkers
{
    public class DamageWorker_BiteWithHediff : DamageWorker_Bite
    {
        protected override void ApplySpecialEffectsToPart(Pawn pawn, float totalDamage, DamageInfo dinfo, DamageResult result)
        {
            base.ApplySpecialEffectsToPart(pawn, totalDamage, dinfo, result);

            DamageWorkerExtension extension = def.GetModExtension<DamageWorkerExtension>();
            if (extension == null || extension.hediffToAdd == null)
                return;
            if (Rand.Value < extension.hediffChance)
            {
                Hediff hediff = HediffMaker.MakeHediff(extension.hediffToAdd, pawn, dinfo.HitPart);
                if (extension.hediffSeverity > 0)
                {
                    hediff.Severity = extension.hediffSeverity;
                }

                pawn.health.AddHediff(hediff, dinfo.HitPart, dinfo);
                if (extension.sendMessage && pawn.Faction == Faction.OfPlayer)
                {
                    Messages.Message("Force.DamageModExtensionDesc".Translate(pawn, extension.hediffToAdd.label), pawn, MessageTypeDefOf.NegativeEvent);
                }
            }
        }
    }
}