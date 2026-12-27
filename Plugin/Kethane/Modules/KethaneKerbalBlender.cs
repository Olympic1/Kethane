using System.Linq;
using Kethane.Story;

namespace Kethane.Modules;

/// <summary>
/// Turns a Kerbal on EVA into Kethane.
/// </summary>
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
        // about the mass of a Kerbal without equipment (0.045 t)
        this.part.RequestResource("Kethane", -25d);
        Logbook.Report(StoryEvent.KerbalBlended, "Kethane", this.vessel.mainBody);
    }
}
