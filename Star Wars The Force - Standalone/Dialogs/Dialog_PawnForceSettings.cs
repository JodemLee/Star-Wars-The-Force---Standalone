using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TheForce_Standalone.Generic;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Dialogs
{
    public class Dialog_PawnForceSettings : Window
    {
        private Pawn pawn;
        private CompClass_ForceUser forceUser;
        private Vector2 scrollPosition;

        public Dialog_PawnForceSettings(Pawn pawn)
        {
            this.pawn = pawn;
            this.forceUser = pawn.GetComp<CompClass_ForceUser>();
            doCloseButton = true;
            forcePause = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(400f, 400f);

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 30f), "Force.Alignment.PawnSettings".Translate(pawn.LabelShortCap));
            Text.Font = GameFont.Small;

            float y = 35f;
            Rect contentRect = new Rect(0f, y, inRect.width, inRect.height - y - CloseButSize.y);
            Rect viewRect = new Rect(0f, 0f, contentRect.width - 20f, CalculateContentHeight());

            Widgets.BeginScrollView(contentRect, ref scrollPosition, viewRect);
            float currentY = 0f;

            Rect colorsHeaderRect = new Rect(0f, currentY, viewRect.width, 25f);
            Text.Font = GameFont.Medium;
            Widgets.Label(colorsHeaderRect, "Force.Alignment.ColorSettings".Translate());
            Text.Font = GameFont.Small;
            currentY += 30f;

            Rect barColorRect = new Rect(0f, currentY, viewRect.width, 30f);
            if (Widgets.ButtonText(barColorRect, "Force.Alignment.ChangeForceBarColor".Translate()))
            {
                Find.WindowStack.Add(new Dialog_ColorPicker(forceUser.barColor, (newColor) =>
                {
                    forceUser.barColor = newColor;
                    forceUser.MarkForRedraw();
                }));
            }
            TooltipHandler.TipRegion(barColorRect, "Force.Alignment.ForceBarColorTooltip".Translate());
            currentY += 35f;

            Rect textColorRect = new Rect(0f, currentY, viewRect.width, 30f);
            if (Widgets.ButtonText(textColorRect, "Force.Alignment.ChangeTextColor".Translate()))
            {
                Color currentTextColor = forceUser.textColor;
                Find.WindowStack.Add(new Dialog_ColorPicker(currentTextColor, (newColor) =>
                {
                    forceUser.textColor = newColor;
                    forceUser.MarkForRedraw();
                }));
            }
            TooltipHandler.TipRegion(textColorRect, "Force.Alignment.TextColorTooltip".Translate());
            currentY += 40f;

            if (forceUser?.Alignment != null)
            {
                Rect darkVisualsRect = new Rect(0f, currentY, viewRect.width, 30f);
                bool darkVisualsEnabled = forceUser.Alignment.enableDarkSideVisuals;
                bool originalValue = darkVisualsEnabled;

                Widgets.CheckboxLabeled(darkVisualsRect, "Force.Alignment.EnableDarkSideVisuals".Translate(), ref darkVisualsEnabled);

                if (darkVisualsEnabled != originalValue)
                {
                    forceUser.Alignment.enableDarkSideVisuals = darkVisualsEnabled;
                    forceUser.MarkForRedraw();
                }

                TooltipHandler.TipRegion(darkVisualsRect, "Force.Alignment.DarkSideVisualsTooltip".Translate());
                currentY += 35f;
            }

            if (ModsConfig.IsActive("lee.theforce.lightsaber") && forceUser != null)
            {
                Rect crystalRect = new Rect(0f, currentY, viewRect.width, 30f);
                bool crystalEnabled = forceUser.enableCrystalTransformation;
                Widgets.CheckboxLabeled(crystalRect, "Force.Alignment.EnableCrystalTransformation".Translate(), ref crystalEnabled);
                forceUser.enableCrystalTransformation = crystalEnabled;
                TooltipHandler.TipRegion(crystalRect, "Force.Alignment.CrystalTransformTooltip".Translate());
                currentY += 35f;
            }

            Widgets.EndScrollView();
        }

        private float CalculateContentHeight()
        {
            float height = 0f;

            height += 30f;
            height += 35f;
            height += 40f;

            if (forceUser?.Alignment != null)
            {
                height += 35f;
            }

            if (ModsConfig.IsActive("lee.theforce.lightsaber") && forceUser != null)
            {
                height += 35f;
            }

            return height;
        }
    }
}