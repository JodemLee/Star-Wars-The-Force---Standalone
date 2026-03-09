using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.HediffComps
{
    public class HediffCompProperties_BodyTransformation : HediffCompProperties
    {
        public int bodyTypeShift = 1;
        public bool increase = true;

        public HediffCompProperties_BodyTransformation()
        {
            this.compClass = typeof(HediffComp_BodyTransformation);
        }
    }

    internal class HediffComp_BodyTransformation : HediffComp
    {
        private BodyTypeDef originalBodyType;

        public HediffCompProperties_BodyTransformation Props => (HediffCompProperties_BodyTransformation)this.props;

        public override void CompPostMake()
        {
            base.CompPostMake();

            if (this.parent.pawn?.story != null)
            {
                originalBodyType = this.parent.pawn.story.bodyType;

                if (CanTransformBodyType(this.parent.pawn))
                {
                    BodyTypeDef newBodyType = GetTransformedBodyType(this.parent.pawn, Props.bodyTypeShift, Props.increase);
                    if (newBodyType != null)
                    {
                        this.parent.pawn.story.bodyType = newBodyType;
                        this.parent.pawn.Drawer.renderer.SetAllGraphicsDirty();
                    }
                }
            }
        }

        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();

            if (this.parent.pawn?.story != null)
            {
                if (originalBodyType != null)
                {
                    this.parent.pawn.story.bodyType = originalBodyType;
                    this.parent.pawn.Drawer.renderer.SetAllGraphicsDirty();
                }
            }
        }

        private bool CanTransformBodyType(Pawn pawn)
        {
            if (pawn.genes != null)
            {
                List<Gene> genesListForReading = pawn.genes.GenesListForReading;
                for (int i = 0; i < genesListForReading.Count; i++)
                {
                    if (genesListForReading[i].def.bodyType.HasValue)
                    {
                        return false;
                    }
                }
            }

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff hediff = hediffs[i];
                if (hediff == this.parent)
                    continue;

                if (hediff.TryGetComp<HediffComp_BodyTransformation>() != null)
                {
                    return false;
                }
            }

            if (TheForce_Standalone.TheForce_Mod.AlienRacesActive &&
                TheForce_Standalone.TheForce_Mod.AlienBodyCheck != null)
            {
                BodyTypeDef testBodyType = GetTransformedBodyType(pawn, Props.bodyTypeShift, Props.increase);
                if (TheForce_Standalone.TheForce_Mod.AlienBodyCheck(pawn, testBodyType) != testBodyType)
                {
                    return false;
                }
            }

            return true;
        }

        private BodyTypeDef GetTransformedBodyType(Pawn pawn, int shift, bool increase)
        {
            List<BodyTypeDef> bodyTypeList;

            if (pawn.gender == Gender.Female)
            {
                bodyTypeList = new List<BodyTypeDef>
                {
                    BodyTypeDefOf.Thin,
                    BodyTypeDefOf.Female,
                    BodyTypeDefOf.Hulk
                };
            }
            else
            {
                bodyTypeList = new List<BodyTypeDef>
                {
                    BodyTypeDefOf.Thin,
                    BodyTypeDefOf.Male,
                    BodyTypeDefOf.Hulk
                };
            }

            BodyTypeDef current = this.parent.pawn.story.bodyType;
            int currentIndex = bodyTypeList.IndexOf(current);
            if (currentIndex == -1) return null;

            int newIndex = increase ? currentIndex + shift : currentIndex - shift;

            newIndex = Mathf.Clamp(newIndex, 0, bodyTypeList.Count - 1);

            return bodyTypeList[newIndex];
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Defs.Look(ref originalBodyType, "originalBodyType");
        }
    }
}