using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Kethane.Utilities;
using Kethane.Vessels.Scanning;

namespace Kethane.Modules.Converter
{
    // The part menu and the action groups
    public partial class KethaneConverter
    {
        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Converter_Activate", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void ActivateConverter()
        {
            IsEnabled = true;
        }

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Converter_Deactivate", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void DeactivateConverter()
        {
            IsEnabled = false;
        }

        [KSPAction("#autoLOC_Kethane_Converter_Activate")]
        public void ActivateConverterAction(KSPActionParam param)
        {
            ActivateConverter();
        }

        [KSPAction("#autoLOC_Kethane_Converter_Deactivate")]
        public void DeactivateConverterAction(KSPActionParam param)
        {
            DeactivateConverter();
        }

        [KSPAction("#autoLOC_Kethane_Converter_Toggle")]
        public void ToggleConverterAction(KSPActionParam param)
        {
            IsEnabled = !IsEnabled;
        }
    }
}
