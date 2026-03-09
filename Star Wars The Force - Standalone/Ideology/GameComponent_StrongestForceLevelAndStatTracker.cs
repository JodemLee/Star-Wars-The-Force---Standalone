using RimWorld;
using Verse;

namespace TheForce_Standalone.Ideology
{
    internal class GameComponent_StrongestForceLevelAndStatTracker : GameComponent
    {
        public int tickCounter = 0;
        public int tickInterval = 4000;

        public GameComponent_StrongestForceLevelAndStatTracker(Game game) : base()
        {
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
        }

        public override void GameComponentTick()
        {
            if (ModsConfig.IdeologyActive)
            {
                if (Find.IdeoManager.classicMode) return;

                tickCounter++;
                if (tickCounter > tickInterval)
                {

                    {
                        Ideo ideo = Current.Game.World.factionManager.OfPlayer.ideos.PrimaryIdeo;

                        if (ideo?.HasPrecept(ForceDefOf.Force_Leader_HighestForceUser) == true)
                        {
                            Pawn bestForceUser = null;
                            int highestForceLevel = 0;

                            foreach (Pawn pawn in PawnsFinder.AllCaravansAndTravellingTransporters_Alive)
                            {
                                int forceLevel = ForceSensitivityUtils.GetForceLevel(pawn);
                                if (forceLevel > highestForceLevel && pawn.ideo?.Ideo == ideo && !pawn.IsSlave)
                                {
                                    highestForceLevel = forceLevel;
                                    bestForceUser = pawn;
                                }
                            }

                            Precept_Role precept_role = bestForceUser?.Ideo?.GetPrecept(PreceptDefOf.IdeoRole_Leader) as Precept_Role;

                            if (precept_role?.ChosenPawnSingle() != bestForceUser)
                            {
                                if (precept_role.RequirementsMet(bestForceUser))
                                {
                                    precept_role.Unassign(precept_role.ChosenPawnSingle(), false);
                                    precept_role.Assign(bestForceUser, true);
                                }
                            }
                        }

                        if (ideo?.HasPrecept(ForceDefOf.Force_Leader_HighestDarkside) == true)
                        {
                            Pawn bestStatPawn = null;
                            float highestStatValue = 0f;

                            foreach (Pawn pawn in PawnsFinder.AllCaravansAndTravellingTransporters_Alive)
                            {
                                if (pawn.ideo?.Ideo == ideo && !pawn.IsSlave)
                                {

                                    float statValue = pawn.GetStatValue(ForceDefOf.Force_Darkside_Attunement, true);
                                    if (statValue > highestStatValue)
                                    {
                                        highestStatValue = statValue;
                                        bestStatPawn = pawn;
                                    }
                                }
                            }

                            Precept_Role precept_role = bestStatPawn?.Ideo?.GetPrecept(PreceptDefOf.IdeoRole_Leader) as Precept_Role;

                            if (precept_role?.ChosenPawnSingle() != bestStatPawn)
                            {
                                if (precept_role.RequirementsMet(bestStatPawn))
                                {
                                    precept_role.Unassign(precept_role.ChosenPawnSingle(), false);
                                    precept_role.Assign(bestStatPawn, true);
                                }
                            }
                        }

                        if (ideo?.HasPrecept(ForceDefOf.Force_Leader_HighestLightside) == true)
                        {
                            Pawn bestStatPawn = null;
                            float highestStatValue = 0f;

                            foreach (Pawn pawn in PawnsFinder.AllCaravansAndTravellingTransporters_Alive)
                            {
                                if (pawn.ideo?.Ideo == ideo && !pawn.IsSlave)
                                {
                                    float statValue = pawn.GetStatValue(ForceDefOf.Force_Lightside_Attunement, true);
                                    if (statValue > highestStatValue)
                                    {
                                        highestStatValue = statValue;
                                        bestStatPawn = pawn;
                                    }
                                }
                            }

                            Precept_Role precept_role = bestStatPawn?.Ideo?.GetPrecept(PreceptDefOf.IdeoRole_Leader) as Precept_Role;

                            if (precept_role?.ChosenPawnSingle() != bestStatPawn)
                            {
                                if (precept_role.RequirementsMet(bestStatPawn))
                                {
                                    precept_role.Unassign(precept_role.ChosenPawnSingle(), false);
                                    precept_role.Assign(bestStatPawn, true);
                                }
                            }
                        }
                    }

                    tickCounter = 0;
                }
            }
        }
    }
}