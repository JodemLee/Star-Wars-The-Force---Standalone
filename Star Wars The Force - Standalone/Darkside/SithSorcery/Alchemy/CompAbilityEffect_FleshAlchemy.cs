using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace TheForce_Standalone.Darkside.SithSorcery.Alchemy
{
    internal class CompAbilityEffect_FleshAlchemy : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (!target.HasThing || !(target.Thing is Pawn pawn))
                return;

            if (target.Pawn != null)
            {
                {
                    int num = ((target.Pawn.RaceProps.litterSizeCurve == null) ? 1 : Mathf.RoundToInt(Rand.ByCurve(target.Pawn.RaceProps.litterSizeCurve)));
                    PawnGenerationRequest request = new PawnGenerationRequest(target.Pawn.kindDef, target.Pawn.Faction, PawnGenerationContext.NonPlayer, null, forceGenerateNewPawn: false, allowDead: false, allowDowned: true, canGeneratePawnRelations: true, mustBeCapableOfViolence: false, 1f, forceAddFreeWarmLayerIfNeeded: false, allowGay: true, allowPregnant: false, allowFood: true, allowAddictions: true, inhabitant: false, certainlyBeenInCryptosleep: false, forceRedressWorldPawnIfFormerColonist: false, worldPawnFactionDoesntMatter: false, 0f, 0f, null, 1f, null, null, null, null, null, null, null, null, null, null, null, null, forceNoIdeo: false, forceNoBackstory: false, forbidAnyTitle: false, forceDead: false, null, null, forcedXenotype: target.Pawn.genes.Xenotype, null, null, 0f, DevelopmentalStage.Newborn);
                    for (int i = 0; i < num; i++)
                    {
                        pawn = PawnGenerator.GeneratePawn(request);
                        if (PawnUtility.TrySpawnHatchedOrBornPawn(pawn, target.Pawn))
                        {
                            if (pawn.playerSettings != null && target.Pawn.playerSettings != null)
                            {
                                pawn.playerSettings.AreaRestrictionInPawnCurrentMap = target.Pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
                            }
                            if (pawn.RaceProps.IsFlesh)
                            {
                                pawn.relations.AddDirectRelation(PawnRelationDefOf.Parent, target.Pawn);
                            }
                            if (target.Pawn.Spawned)
                            {
                                target.Pawn.GetLord()?.AddPawn(pawn);
                            }
                        }
                        else
                        {
                            Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
                        }
                        TaleRecorder.RecordTale(TaleDefOf.GaveBirth, target.Pawn, pawn);
                    }
                }
            }
        }
    }
}
