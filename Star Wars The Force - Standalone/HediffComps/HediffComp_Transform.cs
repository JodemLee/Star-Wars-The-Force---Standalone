using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;
using static UnityEngine.GraphicsBuffer;

namespace TheForce_Standalone.HediffComps
{
    internal class HediffComp_Transform : HediffComp
    {
        public HediffCompProperties_Transform Props => (HediffCompProperties_Transform)props;

        private bool transformationTriggered = false;

        public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
        {
            base.Notify_PawnDied(dinfo, culprit);
            if (culprit == parent && !transformationTriggered)
            {
                TransformPawn();
            }
        }

        private void TransformPawn()
        {
            if (transformationTriggered)
                return;

            transformationTriggered = true;

            Pawn pawn = Pawn;
            if (pawn == null)
                return;

            PawnKindDef kindDef = Props.pawnKind;
            if (kindDef == null)
            {
                Log.Error($"HediffComp_Transform on {pawn} has no pawnKind specified in props");
                return;
            }

            if (!pawn.Dead || pawn.Discarded)
                return;

            Map map = pawn.Corpse.Map;
            if (map == null)
                return;

            IntVec3 position = pawn.Position;
            Rot4 rotation = pawn.Rotation;
            pawn.Corpse?.Destroy();
            Pawn newPawn = PawnGenerator.GeneratePawn(kindDef);
            GenSpawn.Spawn(newPawn, position, map, rotation);
            newPawn.Name = NameTriple.FromString(pawn.Name.ToString());

            if (Props.sendLetter)
            {
                string label = "Force.RakghoulTransformLabel".Translate();
                string text = "Force.RakghoulTransformDescription".Translate(pawn.Label);
                Find.LetterStack.ReceiveLetter(label, text, Props.letterDef ?? LetterDefOf.NegativeEvent, newPawn);
            }
        }
    }

    public class HediffCompProperties_Transform : HediffCompProperties
    {
        public PawnKindDef pawnKind;
        public bool sendLetter = true;
        public LetterDef letterDef = LetterDefOf.NegativeEvent;
        public HediffCompProperties_Transform()
        {
            compClass = typeof(HediffComp_Transform);
        }
    }
}