using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.HediffComps
{
    internal class HediffComp_RefreshGraphics : HediffComp
    {
        private Color originalHairColor;

        public Color hairColor => this.parent.pawn.story.HairColor;

        public override void CompPostMake()
        {
            base.CompPostMake();

            if (this.parent.pawn?.story != null)
            {
                originalHairColor = this.parent.pawn.story.HairColor;

                if (parent.def.hairColorOverride != null)
                {
                    this.parent.pawn.story.HairColor = (Color)parent.def.hairColorOverride;
                }
                this.parent.pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();

            if (this.parent.pawn?.story != null)
            {
                this.parent.pawn.story.HairColor = originalHairColor;
                this.parent.pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref originalHairColor, "originalHairColor");
        }
    }
}