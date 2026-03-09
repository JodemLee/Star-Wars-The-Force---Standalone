using RimWorld;
using System.Linq;
using Verse;
using Verse.AI;

namespace TheForce_Standalone.Darkside.SithSorcery.Alchemy
{
    public class WorkGiver_HaulToAlchemyBench : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial);

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            var benches = pawn.Map.listerBuildings.AllBuildingsColonistOfClass<Building_AlchemyBench>();

            if (!benches.Any())
                return true;

            if (!benches.Any(bench => bench.Active && bench.NeedsIngredients))
                return true;

            return false;
        }

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_AlchemyBench bench))
                return false;

            if (!bench.Active)
                return false;

            if (!bench.NeedsIngredients)
                return false;

            if (!pawn.CanReserve(bench, 1, -1, null, forced))
                return false;

            foreach (var kvp in bench.pendingIngredients)
            {
                if (bench.StoredCountOf(kvp.Key) < kvp.Value)
                {
                    Thing closestIngredient = GenClosest.ClosestThingReachable(
                        pawn.Position,
                        pawn.Map,
                        ThingRequest.ForDef(kvp.Key),
                        PathEndMode.ClosestTouch,
                        TraverseParms.For(pawn),
                        maxDistance: 9999f,
                        validator: thing => !thing.IsForbidden(pawn) && pawn.CanReserve(thing)
                    );

                    if (closestIngredient != null)
                        return true;
                }
            }

            return false;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building_AlchemyBench bench) || !bench.Active || !bench.NeedsIngredients)
                return null;

            foreach (var kvp in bench.pendingIngredients)
            {
                int storedCount = bench.StoredCountOf(kvp.Key);
                if (storedCount >= kvp.Value)
                    continue;

                int needed = kvp.Value - storedCount;

                Thing closestIngredient = FindClosestIngredient(pawn, kvp.Key);

                if (closestIngredient != null)
                {
                    // Calculate how many to take (don't take more than needed)
                    int countToHaul = needed;
                    if (countToHaul > closestIngredient.stackCount)
                        countToHaul = closestIngredient.stackCount;

                    // Create a custom haul job with the correct count
                    Job job = JobMaker.MakeJob(JobDefOf.HaulToContainer, closestIngredient, bench);
                    job.count = countToHaul;
                    return job;
                }
            }

            return null;
        }

        private Thing FindClosestIngredient(Pawn pawn, ThingDef thingDef)
        {
            return GenClosest.ClosestThingReachable(
                pawn.Position,
                pawn.Map,
                ThingRequest.ForDef(thingDef),
                PathEndMode.ClosestTouch,
                TraverseParms.For(pawn),
                validator: thing =>
                    !thing.IsForbidden(pawn) &&
                    pawn.CanReserve(thing)
            );
        }
    }
}