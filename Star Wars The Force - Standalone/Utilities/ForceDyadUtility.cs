using RimWorld;
using System.Collections.Generic;
using System.Linq;
using TheForce_Standalone.Generic;
using TheForce_Standalone.Mod_Extensions;
using Verse;

namespace TheForce_Standalone.Utilities
{
    public static class ForceDyadUtility
    {
        public static void TryCreateForceDyadPairs(List<Pawn> pawns, Faction faction)
        {
            if (pawns.Count == 0)
            {
                return;
            }

            var dyadPawns = pawns.FindAll(p =>
                (p.story?.Childhood?.GetModExtension<ModExtension_Twins>() != null) ||
                (p.story?.Adulthood?.GetModExtension<ModExtension_Twins>() != null));

            if (dyadPawns.Count == 0)
            {
                return;
            }

            int pairsCreated = 0;
            var pawnsToAdd = new List<Pawn>();

            foreach (var dyadPawn in dyadPawns)
            {
                if (HasSiblingInGroup(dyadPawn, pawns))
                {
                    continue;
                }

                Pawn twin = CreateDyadTwin(dyadPawn, faction);
                if (twin != null)
                {
                    pawnsToAdd.Add(twin);
                    pairsCreated++;
                }
            }

            if (pawnsToAdd.Count > 0)
            {
                pawns.AddRange(pawnsToAdd);
            }
        }

        private static bool HasSiblingInGroup(Pawn pawn, List<Pawn> group)
        {
            return group.Any(p => p != pawn && AreSiblings(pawn, p));
        }

        private static bool AreSiblings(Pawn pawn1, Pawn pawn2)
        {
            return ParentRelationUtility.HasSameMother(pawn1, pawn2);
        }

        private static Pawn CreateDyadTwin(Pawn original, Faction faction)
        {
            try
            {
                Pawn twin = PawnCloningUtility.Duplicate(original);
                PawnCloningUtility.CopyApparel(original, twin);
                PawnCloningUtility.CopyEquipment(original, twin);
                twin.story.birthLastName = original.story.birthLastName;
                twin.Name = PawnBioAndNameGenerator.GeneratePawnName(twin);

                Pawn mother = ParentRelationUtility.GetMother(original);
                if (mother != null)
                {
                    ParentRelationUtility.SetMother(twin, mother);
                }

                return twin;
            }
            catch
            {
                return null;
            }
        }
    }


}