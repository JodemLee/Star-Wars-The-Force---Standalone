using RimWorld;
using System.Linq;
using Verse;

namespace TheForce_Standalone.Generic
{
    internal class CompAbilityEffect_Shatterpoint : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            if (target.Thing is not Pawn)
            {
                DestroyNonPawnTarget(target.Thing);
                return;
            }

            NotifyMeleeAttackOn(target);
            AttackTarget(target);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            Pawn pawn = target.Pawn;
            if (pawn != null)
            {
                if (!Props.canTargetBaby && !AbilityUtility.ValidateMustNotBeBaby(pawn, throwMessages, parent))
                {
                    return false;
                }
                if (!Props.canTargetBosses && pawn.kindDef.isBoss)
                {
                    return false;
                }
            }
            if (target.Thing is not Pawn)
            {
                return target.Thing.def.destroyable;
            }
            return true;
        }


        protected void NotifyMeleeAttackOn(LocalTargetInfo target)
        {
            if (target.HasThing && target.Thing.Position != parent.pawn.Position)
            {
                parent.pawn.Drawer.Notify_MeleeAttackOn(target.Thing);
            }
        }

        protected virtual void AttackTarget(LocalTargetInfo target)
        {
            if (target.Pawn != null)
            {
                BodyPartRecord weakestPart = FindWeakestArmorPart(target.Pawn);

                if (weakestPart != null)
                {
                    Messages.Message("Shatterpoint targets " + target.Pawn.Name + "'s " + weakestPart.Label + ".", target.Pawn, MessageTypeDefOf.NeutralEvent);
                    DestroyLimb(parent.pawn, target.Pawn, weakestPart);
                }
                else
                {
                    parent.pawn.meleeVerbs.TryMeleeAttack(target.Pawn, parent.pawn.equipment.PrimaryEq.PrimaryVerb, true);
                }
            }
        }

        private void DestroyNonPawnTarget(Thing thing)
        {
            if (thing == null || thing.Destroyed)
                return;

            if (!thing.Destroyed)
            {
                thing.Destroy(DestroyMode.KillFinalize);
            }

            Messages.Message("Shatterpoint instantly destroys " + thing.Label + ".", thing, MessageTypeDefOf.NeutralEvent);
        }

        private BodyPartRecord FindWeakestArmorPart(Pawn target)
        {
            if (target == null || target.health == null)
                return null;

            var validParts = target.health.hediffSet.GetNotMissingParts()
                .Where(part => part.depth == BodyPartDepth.Outside && part.coverageAbs > 0)
                .ToList();

            if (!validParts.Any())
                return null;

            ThingWithComps weapon = parent.pawn.equipment?.Primary;
            Tool selectedTool = SelectWeightedTool(weapon?.def?.tools);
            float armorPenetration = selectedTool?.armorPenetration ?? 0.1f;

            BodyPartRecord weakestPart = null;
            float lowestEffectiveArmor = float.MaxValue;

            foreach (BodyPartRecord part in validParts)
            {
                float armorRating = GetArmorRatingForPart(target, part);
                float effectiveArmor = armorRating - armorPenetration;
                if (effectiveArmor < 0) effectiveArmor = 0;

                if (effectiveArmor < lowestEffectiveArmor)
                {
                    lowestEffectiveArmor = effectiveArmor;
                    weakestPart = part;
                }
            }

            return weakestPart;
        }

        private float GetArmorRatingForPart(Pawn pawn, BodyPartRecord part)
        {
            if (pawn.apparel?.WornApparel == null)
                return 0.1f;

            var coveringApparel = pawn.apparel.WornApparel
                .Where(apparel => apparel.def.apparel.CoversBodyPart(part))
                .ToList();

            if (!coveringApparel.Any())
                return 0.1f;

            float bestSharpArmor = coveringApparel.Max(apparel => apparel.GetStatValue(StatDefOf.ArmorRating_Sharp));
            float bestBluntArmor = coveringApparel.Max(apparel => apparel.GetStatValue(StatDefOf.ArmorRating_Blunt));

            return (bestSharpArmor + bestBluntArmor) / 2f;
        }

        public static void DestroyLimb(Pawn CasterPawn, Pawn target, BodyPartRecord limb)
        {
            ThingWithComps weapon = CasterPawn.equipment?.Primary;
            Tool selectedTool = SelectWeightedTool(weapon.def.tools);
            int damageAmount = (int)(limb.def.GetMaxHealth(target) * 1.5f);
            ToolCapacityDef mainCapacity = selectedTool.capacities.FirstOrDefault();
            DamageDef damageType = mainCapacity?.Maneuvers.FirstOrDefault().verb.meleeDamageDef ?? DamageDefOf.Cut;
            var damageInfo = new DamageInfo(damageType, damageAmount, selectedTool.armorPenetration, -1, CasterPawn, limb, weapon.def);
            target.TakeDamage(damageInfo);
        }

        public static Tool SelectWeightedTool(System.Collections.Generic.List<Tool> tools)
        {
            if (tools == null || !tools.Any())
                return null;

            return tools.MaxBy(tool => tool.power);
        }
    }
}