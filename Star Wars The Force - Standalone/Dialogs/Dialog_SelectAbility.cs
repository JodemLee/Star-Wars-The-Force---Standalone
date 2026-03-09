using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Dialogs
{
    public class Dialog_SelectAbilityForTranscribe : Window
    {
        private Pawn caster;
        private List<AbilityDef> abilities;
        private System.Action<AbilityDef> onAbilitySelected;
        private Vector2 scrollPosition;

        public Dialog_SelectAbilityForTranscribe(Pawn caster, List<AbilityDef> abilities, System.Action<AbilityDef> onAbilitySelected)
        {
            this.caster = caster;
            this.abilities = abilities;
            this.onAbilitySelected = onAbilitySelected;

            doCloseButton = true;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
        }

        public override Vector2 InitialSize => new Vector2(550f, 600f);

        public override void DoWindowContents(Rect inRect)
        {
            // Header
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0, 0, inRect.width, 30f), "Force.SelectAbilityToTranscribe".Translate());
            Text.Font = GameFont.Small;

            Widgets.Label(new Rect(0, 35f, inRect.width, 25f), "Force.SelectAbilityInstruction".Translate());

            // Scrollable list
            Rect outRect = new Rect(0, 65f, inRect.width, inRect.height - 65f - CloseButSize.y);
            Rect viewRect = new Rect(0, 0, outRect.width - 20f, abilities.Count * 80f);

            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

            float y = 0;
            for (int i = 0; i < abilities.Count; i++)
            {
                AbilityDef ability = abilities[i];
                Rect rect = new Rect(0, y, viewRect.width, 75f);

                // Alternate background
                if (i % 2 == 0)
                    Widgets.DrawLightHighlight(rect);

                // Mouseover highlight
                if (Mouse.IsOver(rect))
                    Widgets.DrawHighlight(rect);

                // Ability icon
                Rect iconRect = new Rect(5f, y + 10f, 55f, 55f);
                if (ability.uiIcon != null)
                    GUI.DrawTexture(iconRect, ability.uiIcon);
                else
                    Widgets.DrawTextureFitted(iconRect, BaseContent.GreyTex, 1f);

                // Ability info
                Rect infoRect = new Rect(65f, y + 5f, viewRect.width - 170f, 65f);

                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(infoRect.x, infoRect.y, infoRect.width, 25f), ability.LabelCap);
                Text.Font = GameFont.Small;

                // Description (truncated)
                string description = ability.description;
                if (description.Length > 100)
                    description = description.Substring(0, 100) + "...";

                Widgets.Label(new Rect(infoRect.x, infoRect.y + 25f, infoRect.width, 40f), description);

                // Select button
                Rect buttonRect = new Rect(viewRect.width - 100f, y + 25f, 90f, 25f);
                if (Widgets.ButtonText(buttonRect, "Select".Translate()))
                {
                    onAbilitySelected?.Invoke(ability);
                    Close();
                }

                y += 80f;
            }

            Widgets.EndScrollView();
        }
    }
}
