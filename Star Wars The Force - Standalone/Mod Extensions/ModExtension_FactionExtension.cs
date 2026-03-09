using RimWorld;
using System.Collections.Generic;
using Verse;

namespace TheForce_Standalone.Generic
{
    internal class ModExtension_FactionExtension : DefModExtension
    {
        public List<FactionDef> permanentEnemyFactions;
        public int forcePowerLimit;
        public PawnGroupKindDef investigationGroupKindDef;
        public string tempFactionName;


    }
}
