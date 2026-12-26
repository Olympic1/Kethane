using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Utilities;
using Kethane.Vessels.Scanning;
using Kethane.Windows.Map;
using UnityEngine;

namespace Kethane.Modules.Detector
{
    // The part menu and the action groups
    public partial class KethaneDetector
    {
        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Detector_Activate", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void EnableDetection()
        {
            SetDetecting(true);
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Detector_Deactivate", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void DisableDetection()
        {
            SetDetecting(false);
        }

        [KSPAction("#autoLOC_Kethane_Detector_Activate")]
        public void EnableDetectionAction(KSPActionParam param)
        {
            EnableDetection();
        }

        [KSPAction("#autoLOC_Kethane_Detector_Deactivate")]
        public void DisableDetectionAction(KSPActionParam param)
        {
            DisableDetection();
        }

        [KSPAction("#autoLOC_Kethane_Detector_Toggle")]
        public void ToggleDetectionAction(KSPActionParam param)
        {
            SetDetecting(!IsDetecting);
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Detector_EnableTone", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void EnableSounds()
        {
            ScanningSound = true;
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Detector_DisableTone", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void DisableSounds()
        {
            ScanningSound = false;
        }
    }
}
