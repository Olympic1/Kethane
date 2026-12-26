using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Modules.Particles;
using Kethane.Utilities;
using Kethane.Vessels.Scanning;
using Kethane.Windows.Map;
using UnityEngine;

namespace Kethane.Modules.Drill
{
    // The part menu and the action groups
    public partial class KethaneExtractor
    {
        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Deploy", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void DeployDrill()
        {
            // a newly deployed drill starts right away
            if (animator.CurrentState == ExtractorState.Retracted) { IsStopped = false; }
            animator.Deploy();
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Retract", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void RetractDrill()
        {
            animator.Retract();
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Start", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void StartDrill()
        {
            if (canStop()) { IsStopped = false; }
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Stop", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void StopDrill()
        {
            if (canStop()) { IsStopped = true; }
        }

        [KSPAction("#autoLOC_Kethane_Drill_Start")]
        public void StartDrillAction(KSPActionParam param)
        {
            StartDrill();
        }

        [KSPAction("#autoLOC_Kethane_Drill_Stop")]
        public void StopDrillAction(KSPActionParam param)
        {
            StopDrill();
        }

        [KSPAction("#autoLOC_Kethane_Drill_StartStop")]
        public void StartStopDrillAction(KSPActionParam param)
        {
            if (IsStopped) { StartDrill(); } else { StopDrill(); }
        }

        [KSPAction("#autoLOC_Kethane_Drill_Deploy")]
        public void DeployDrillAction(KSPActionParam param)
        {
            DeployDrill();
        }

        [KSPAction("#autoLOC_Kethane_Drill_Retract")]
        public void RetractDrillAction(KSPActionParam param)
        {
            RetractDrill();
        }

        [KSPAction("#autoLOC_Kethane_Drill_Toggle")]
        public void ToggleDrillAction(KSPActionParam param)
        {
            if (animator.CurrentState == ExtractorState.Deployed || animator.CurrentState == ExtractorState.Deploying)
            {
                RetractDrill();
            }
            else
            {
                DeployDrill();
            }
        }
    }
}
