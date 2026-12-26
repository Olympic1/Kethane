using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Kethane.Modules.Particles;
using Kethane.Utilities;
using Kethane.Vessels.Scanning;
using UnityEngine;

namespace Kethane.Modules.Turbine
{
    // The part menu and the action groups
    public partial class KethaneGenerator
    {
        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Generator_Enable", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void Enable()
        {
            Enabled = true;
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Generator_Disable", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void Disable()
        {
            Enabled = false;
        }

        [KSPAction("#autoLOC_Kethane_Generator_Enable")]
        public void EnableAction(KSPActionParam param) { Enable(); }

        [KSPAction("#autoLOC_Kethane_Generator_Disable")]
        public void DisableAction(KSPActionParam param) { Disable(); }

        [KSPAction("#autoLOC_Kethane_Generator_Toggle")]
        public void ToggleAction(KSPActionParam param)
        {
            Enabled = !Enabled;
        }
    }
}
