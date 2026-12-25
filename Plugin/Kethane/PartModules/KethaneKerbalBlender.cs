using System.Linq;

namespace Kethane.PartModules
{
    public class KethaneKerbalBlender : PartModule
    {
        [KSPEvent(guiName = "#autoLOC_Kethane_BlendKerbal", externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f)]
        public void ConsumeKerbal()
        {
            var vessel = FlightGlobals.ActiveVessel;
            if (!vessel.isEVA) { return; }
            if (vessel.GetVesselCrew().Any(k => k.isBadass))
            {
                vessel.rootPart.explosionPotential = 10000;
            }
            FlightGlobals.ForceSetActiveVessel(this.vessel);
            vessel.rootPart.explode();
            this.part.RequestResource("Kethane", -150d);
        }
    }
}
