using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RimWorld;
using Verse;

namespace TheForce_Standalone.DamageWorkers
{
    public class DamageWorker_ScratchWithHediff : DamageWorker_Scratch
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

    public class DamageWorkerExtension : DefModExtension
    {
        public HediffDef hediffToAdd;
        public float hediffChance = 1.0f;
        public float hediffSeverity = -1f;
        public bool sendMessage = false;
    }
}