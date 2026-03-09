using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.HediffComps
{
    public class HediffComp_ForceChoke : HediffComp_ThingHolder
    {
        private int chokingTicks;
        private Pawn victim;
        public new HediffCompProperties_ForceChoke Props => (HediffCompProperties_ForceChoke)props;
        public Pawn Victim
        {
            get
            {
                if (victim == null || victim.Destroyed)
                {
                    victim = HeldThing as Pawn;
                }
                return victim;
            }
        }

        public override void CompPostMake()
        {
            base.CompPostMake();
            chokingTicks = 0;
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);

            if (Victim == null || Victim.Dead)
            {
                if (Victim != null && Victim.Dead)
                {
                    Pawn.health.RemoveHediff(this.parent);
                }
                return;
            }

            chokingTicks++;

            if (chokingTicks % Props.damageIntervalTicks == 0)
            {
                ApplyChokeDamage();
            }
        }

        private void ApplyChokeDamage()
        {
            if (Victim == null || Victim.Dead) return;

            try
            {
                DamageInfo dinfo = new DamageInfo(
                    Props.chokeDamageDef ?? DamageDefOf.Blunt,
                    Props.damagePerInterval,
                    Props.armorPenetration,
                    -1f,
                    Pawn,
                    null,
                    Victim.def
                );
                if (Props.targetNeck)
                {
                    BodyPartRecord neck = Victim.health.hediffSet.GetNotMissingParts()
                        .FirstOrDefault(p => p.def == BodyPartDefOf.Neck || p.def.tags.Contains(BodyPartTagDefOf.BreathingPathway));

                    if (neck != null)
                    {
                        dinfo.SetHitPart(neck);
                    }
                }
                Victim.TakeDamage(dinfo);
            }
            catch (System.Exception ex)
            {
                Log.Error($"Error applying Force Choke damage: {ex}");
            }
        }

        public override string CompTipStringExtra
        {
            get
            {
                if (Victim != null && !Victim.Dead)
                {
                    return $"Choking {Victim.LabelShortCap}";
                }
                return base.CompTipStringExtra;
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref chokingTicks, "chokingTicks", 0);
            Scribe_References.Look(ref victim, "victim");
        }
    }

    public class HediffCompProperties_ForceChoke : HediffCompProperties_ThingHolder
    {
        // Just the essentials
        public DamageDef chokeDamageDef = DamageDefOf.Blunt;
        public float damagePerInterval = 3f;
        public int damageIntervalTicks = 30; // Every 0.5 seconds
        public float armorPenetration = 0f;
        public bool targetNeck = true;

        public HediffCompProperties_ForceChoke()
        {
            compClass = typeof(HediffComp_ForceChoke);
        }
    }
}