using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;
using Verse.AI;

namespace TheForce_Standalone.MentalStates
{
    internal class MentalState_Morichro : MentalState
    {
        public override void MentalStateTick(int delta)
        {
            if (pawn.jobs.curJob != null && pawn.jobs.curJob.def != JobDefOf.Wait)
            {
                pawn.jobs.StopAll();
            }
            if (pawn.jobs.curJob == null || pawn.jobs.curJob.def != JobDefOf.Wait)
            {
                pawn.jobs.StartJob(new Job(JobDefOf.Wait, LocalTargetInfo.Invalid)
                {
                    expiryInterval = 30
                },
                JobCondition.InterruptForced);
            }
            base.MentalStateTick(delta);
        }

        public override void PostStart(string reason)
        {
            base.PostStart(reason);
            pawn.jobs.StopAll();
            pawn.jobs.StartJob(new Job(JobDefOf.Wait, LocalTargetInfo.Invalid)
            {
                expiryInterval = int.MaxValue 
            },
            JobCondition.InterruptForced);
        }

        public override bool AllowRestingInBed => false;

        public override RandomSocialMode SocialModeMax() => RandomSocialMode.Off;
    }
}
