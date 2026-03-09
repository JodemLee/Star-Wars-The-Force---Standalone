using Verse;

namespace TheForce_Standalone.HediffComps
{
    internal class Hediff_ExtraDamage : HediffWithComps
    {
        private HediffExtension_ExtraDamage Props =>
            def.GetModExtension<HediffExtension_ExtraDamage>();

        public override void Notify_PawnDamagedThing(Thing thing, DamageInfo dinfo, Verse.DamageWorker.DamageResult result)
        {
            base.Notify_PawnDamagedThing(thing, dinfo, result);

            if (Props == null)
                return;

            if (!Rand.Chance(Props.chanceToTrigger))
                return;

            if (thing == null || thing.Destroyed)
                return;

            ApplyExtraDamage(thing, dinfo, result);
        }

        private void ApplyExtraDamage(Thing target, DamageInfo originalDinfo, Verse.DamageWorker.DamageResult originalResult)
        {
            if (Props.extraDamageDef == null)
                return;

            float extraDamage = originalResult.totalDamageDealt * Props.damageMultiplier;

            DamageInfo extraDmg = new DamageInfo(
                Props.extraDamageDef,
                extraDamage,
                originalDinfo.ArmorPenetrationInt,
                originalDinfo.Angle,
                null,
                originalDinfo.HitPart,
                originalDinfo.Weapon
            );

            // Apply the damage
            target.TakeDamage(extraDmg);
        }
    }

    public class HediffExtension_ExtraDamage : DefModExtension
    {
        public DamageDef extraDamageDef;
        public float damageMultiplier = 0.5f;
        public float chanceToTrigger = 1f;
    }
}
