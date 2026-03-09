using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TheForce_Standalone.PawnRenderNodes;
using UnityEngine;
using Verse;

namespace TheForce_Standalone.Misc
{
    [StaticConstructorOnStartup]
    public static class InitializeForceUserComp
    {
        static InitializeForceUserComp()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.race?.Humanlike ?? false)
                {
                    bool hasForceUser = def.comps?.Any(cp => cp.compClass == typeof(CompClass_ForceUser)) ?? false;
                    if (!hasForceUser)
                    {
                        CompProperties_ForceUser props = new CompProperties_ForceUser()
                        {
                            compClass = typeof(CompClass_ForceUser),
                            renderNodeProperties = GetDefaultRenderNodes()
                        };

                        def.comps.Add(props);
                        props.ResolveReferences(def);
                    }
                }
            }
        }

        private static List<PawnRenderNodeProperties> GetDefaultRenderNodes()
        {
            return new List<PawnRenderNodeProperties>
            {
                new PawnRenderNodeProperties_AlignmentCondition()
                {
                    texPath = "Things/Pawn/Humanlike/HeadAttachments/SithEyes/Male/SithEyes_Male",
                    texPathFemale = "Things/Pawn/Humanlike/HeadAttachments/SithEyes/Female/SithEyes_Female",
                    workerClass = typeof(PawnRenderNodeWorker_AlignmentConditions),
                    parentTagDef = PawnRenderNodeTagDefOf.Head,
                    anchorTag = PawnDrawUtility.AnchorTagEyeRight,
                    alignment = Alignment.AlignmentType.Darkside,
                    requiredAlignment = 100f,
                    rotDrawMode = RotDrawMode.Fresh | RotDrawMode.Rotting,
                    drawSize = new Vector2(0.2f, 0.2f),
                    side = PawnRenderNodeProperties.Side.Right,
                    drawData = (DrawData)CreateDrawDataForRightEye()
                },
                new PawnRenderNodeProperties_AlignmentCondition()
                {
                    texPath = "Things/Pawn/Humanlike/HeadAttachments/SithEyes/Male/SithEyes_Male",
                    texPathFemale = "Things/Pawn/Humanlike/HeadAttachments/SithEyes/Female/SithEyes_Female",
                    workerClass = typeof(PawnRenderNodeWorker_AlignmentConditions),
                    parentTagDef = PawnRenderNodeTagDefOf.Head,
                    anchorTag = PawnDrawUtility.AnchorTagEyeLeft,
                    alignment = Alignment.AlignmentType.Darkside,
                    requiredAlignment = 100f,
                    rotDrawMode = RotDrawMode.Fresh | RotDrawMode.Rotting,
                    drawSize = new Vector2(0.2f, 0.2f),
                    side = PawnRenderNodeProperties.Side.Left,
                    drawData = (DrawData)CreateDrawDataForLeftEye()
                }
            };
        }

        private static object CreateDrawDataForRightEye()
        {
            Type drawDataType = typeof(PawnRenderNodeProperties).Assembly.GetType("Verse.DrawData");
            Type rotationalDataType = drawDataType.GetNestedType("RotationalData");

            object defaultRotationalData = CreateRotationalData(rotationalDataType,
                rotation: null,
                layer: 54f,
                offset: new Vector3(0f, 0f, -0.25f));

            MethodInfo newWithDataMethod = drawDataType.GetMethod("NewWithData", BindingFlags.Public | BindingFlags.Static);
            if (newWithDataMethod != null)
            {
                Array rotationalDataArray = Array.CreateInstance(rotationalDataType, 1);
                rotationalDataArray.SetValue(defaultRotationalData, 0);
                return newWithDataMethod.Invoke(null, new object[] { rotationalDataArray });
            }

            return null;
        }

        private static object CreateDrawDataForLeftEye()
        {
            Type drawDataType = typeof(PawnRenderNodeProperties).Assembly.GetType("Verse.DrawData");
            Type rotationalDataType = drawDataType.GetNestedType("RotationalData");

            object defaultRotationalData = CreateRotationalData(rotationalDataType,
                rotation: null,
                layer: 54f,
                offset: new Vector3(0f, 0f, -0.25f),
                flip: true);

            object dataWestRotationalData = CreateRotationalData(rotationalDataType,
                rotation: Rot4.West,
                flip: false);

            MethodInfo newWithDataMethod = drawDataType.GetMethod("NewWithData", BindingFlags.Public | BindingFlags.Static);
            if (newWithDataMethod != null)
            {
                Array rotationalDataArray = Array.CreateInstance(rotationalDataType, 2);
                rotationalDataArray.SetValue(defaultRotationalData, 0);
                rotationalDataArray.SetValue(dataWestRotationalData, 1);
                return newWithDataMethod.Invoke(null, new object[] { rotationalDataArray });
            }

            return null;
        }

        private static object CreateRotationalData(Type rotationalDataType, Rot4? rotation = null, float? layer = null,
            Vector3? offset = null, float? rotationOffset = null, Vector2? pivot = null, bool? flip = null)
        {
            object rotationalData = Activator.CreateInstance(rotationalDataType);

            if (rotation.HasValue)
            {
                FieldInfo rotationField = rotationalDataType.GetField("rotation");
                rotationField.SetValue(rotationalData, rotation.Value);
            }

            if (layer.HasValue)
            {
                FieldInfo layerField = rotationalDataType.GetField("layer");
                layerField.SetValue(rotationalData, layer.Value);
            }

            if (offset.HasValue)
            {
                FieldInfo offsetField = rotationalDataType.GetField("offset");
                offsetField.SetValue(rotationalData, offset.Value);
            }

            if (rotationOffset.HasValue)
            {
                FieldInfo rotationOffsetField = rotationalDataType.GetField("rotationOffset");
                rotationOffsetField.SetValue(rotationalData, rotationOffset.Value);
            }

            if (pivot.HasValue)
            {
                FieldInfo pivotField = rotationalDataType.GetField("pivot");
                pivotField.SetValue(rotationalData, pivot.Value);
            }

            if (flip.HasValue)
            {
                FieldInfo flipField = rotationalDataType.GetField("flip");
                flipField.SetValue(rotationalData, flip.Value);
            }

            return rotationalData;
        }
    }
}
