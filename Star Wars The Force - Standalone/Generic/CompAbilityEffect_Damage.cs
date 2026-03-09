using RimWorld;
using System.Linq;
using Verse;

namespace TheForce_Standalone.Generic
{
    public class CompAbilityEffect_Damage : CompAbilityEffect
    {
        public new CompProperties_AbilityEffect_Damage Props => (CompProperties_AbilityEffect_Damage)props;

        public float GetDamageAmount()
        {
            float baseDamage = Props.damageAmount;

            if (Props.damageMultiplierStat != null && parent.pawn != null)
            {
                float multiplier = parent.pawn.GetStatValue(Props.damageMultiplierStat);
                baseDamage *= multiplier;
            }

            return baseDamage;
        }

        public float GetArmorPenetration()
        {
            float baseAP = Props.armorPenetration;
            return baseAP;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (target.HasThing && target.Thing is Pawn targetPawn)
            {
                ApplyDamageToPawn(targetPawn);
            }
            else if (target.HasThing && Props.canDamageNonPawns)
            {
                ApplyDamageToThing(target.Thing);
            }
        }

        private void ApplyDamageToPawn(Pawn targetPawn)
        {
            float finalDamage = GetDamageAmount();
            float finalAP = GetArmorPenetration();

            DamageInfo damageInfo = new DamageInfo(
                Props.damageDef,
                finalDamage,
                finalAP,
                instigator: parent.pawn,
                hitPart: GetHitPart(targetPawn),
                weapon: null,
                category: DamageInfo.SourceCategory.ThingOrUnknown
            );

            if (Props.hediffToApply != null && Rand.Chance(Props.hediffChance))
            {
                Hediff hediff = HediffMaker.MakeHediff(Props.hediffToApply, targetPawn);
                hediff.Severity = Props.hediffSeverity;
                targetPawn.health.AddHediff(hediff, GetBodyPart(targetPawn));
            }
            targetPawn.TakeDamage(damageInfo);
        }

        private void ApplyDamageToThing(Thing targetThing)
        {
            float finalDamage = GetDamageAmount();
            float finalAP = GetArmorPenetration();

            DamageInfo damageInfo = new DamageInfo(
                Props.damageDef,
                finalDamage,
                finalAP,
                instigator: parent.pawn,
                category: DamageInfo.SourceCategory.ThingOrUnknown
            );

            targetThing.TakeDamage(damageInfo);
        }

        private BodyPartRecord GetBodyPart(Pawn pawn)
        {
            if (Props.bodyPartToAffect == null)
                return null;

            return pawn.health.hediffSet.GetNotMissingParts()
                .FirstOrDefault(x => x.def == Props.bodyPartToAffect);
        }

        private BodyPartRecord GetHitPart(Pawn pawn)
        {
            if (Props.alwaysHitHead)
                return pawn.health.hediffSet.GetNotMissingParts()
                    .FirstOrDefault(x => x.def == BodyPartDefOf.Head);

            if (Props.bodyPartToAffect != null)
                return GetBodyPart(pawn);
            if (Props.bodyPartToAffect == null)
                return pawn.health.hediffSet.GetNotMissingParts().RandomElement();
            return null;

        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (!base.Valid(target, throwMessages))
                return false;

            if (target.Pawn != null)
            {
                if (!Props.canDamageDead && target.Pawn.Dead)
                {
                    if (throwMessages)
                        Messages.Message("CannotUseOnDeadPawn".Translate(), target.Pawn, MessageTypeDefOf.RejectInput);
                    return false;
                }

                if (!Props.allowFriendlyFire && target.Pawn.Faction == parent.pawn.Faction && !Props.canTargetSelf && target.Pawn != parent.pawn)
                {
                    if (throwMessages)
                        Messages.Message("CannotUseOnFriendly".Translate(), target.Pawn, MessageTypeDefOf.RejectInput);
                    return false;
                }

                if (!Props.canTargetSelf && target.Pawn == parent.pawn)
                {
                    if (throwMessages)
                        Messages.Message("CannotUseOnSelf".Translate(), parent.pawn, MessageTypeDefOf.RejectInput);
                    return false;
                }
            }

            return true;
        }

        public override string ExtraTooltipPart()
        {
            if (Props.damageAmount > 0)
            {
                float finalDamage = GetDamageAmount();
                string damageText = string.Format("Damage: {0} {1}",
                    finalDamage.ToString("F1"),
                    Props.damageDef.label);

                if (Props.damageMultiplierStat != null && parent.pawn != null)
                {
                    float multiplier = parent.pawn.GetStatValue(Props.damageMultiplierStat);
                    damageText += string.Format("\n({0} × {1:F1} from {2})",
                        Props.damageAmount.ToString("F1"),
                        multiplier,
                        Props.damageMultiplierStat.label);
                }

                return damageText;
            }
            return base.ExtraTooltipPart();
        }
    }

    public class CompProperties_AbilityEffect_Damage : CompProperties_AbilityEffect
    {
        public DamageDef damageDef;
        public float damageAmount = 10f;
        public float armorPenetration = 0f;
        public HediffDef hediffToApply;
        public float hediffChance = 1f;
        public float hediffSeverity = 1f;
        public BodyPartDef bodyPartToAffect;
        public bool alwaysHitHead = false;
        public bool canDamageDead = false;
        public bool canDamageNonPawns = false;
        public bool allowFriendlyFire = true;
        public bool canTargetSelf = false;
        public DamageDef extraEffectOnDeath;
        public StatDef damageMultiplierStat;

        public float minDamage = 0f;
        public float maxDamage = 9999f;

        public CompProperties_AbilityEffect_Damage()
        {
            compClass = typeof(CompAbilityEffect_Damage);
        }
    }
}