using System;
using System.Linq;

namespace Kethane.Modules.Turbine;

/// <summary>
/// Air intake of the turbine: takes more at higher speed, whatever the direction. Unlike the stock intakes it works
/// in any atmosphere, with or without oxygen.
/// </summary>
public class OrthogonalIntake : PartModule
{
    [KSPField(isPersistant = false)]
    public string Resource;

    // the flow rates are in m³ of atmosphere per second: at rest, extra at full thrust, and extra per m/s
    [KSPField(isPersistant = false)]
    public float BaseFlowRate;

    [KSPField(isPersistant = false)]
    public float PowerFlowRate;

    [KSPField(isPersistant = false)]
    public float SpeedFlowRate;

    [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_IntakeFlowRate", guiFormat = "F1", guiUnits = "m³/s")]
    public float AirFlow;

    private ModuleEngines engine;
    private double resourceDensity;

    public override void OnStart(StartState state)
    {
        engine = part.Modules.OfType<ModuleEngines>().FirstOrDefault();
        var definition = PartResourceLibrary.Instance.GetDefinition(Resource);
        resourceDensity = definition != null ? definition.density : 0;
    }

    public void FixedUpdate()
    {
        if (!HighLogic.LoadedSceneIsFlight || resourceDensity <= 0) { return; }

        double airDensity = this.part.vessel.atmDensity;
        if (airDensity <= 0 || isUnderwater())
        {
            AirFlow = 0;
            return;
        }

        double amount = BaseFlowRate;

        double throttle = engine != null && engine.maxThrust > 0 ? engine.finalThrust / engine.maxThrust : 0;
        amount += throttle * PowerFlowRate;

        double airSpeed = this.part.vessel.srf_velocity.magnitude;
        amount += airSpeed * SpeedFlowRate;

        amount = Math.Max(amount, 0);
        AirFlow = (float)amount;

        amount *= TimeWarp.fixedDeltaTime;
        // the atmosphere is in kg/m³, the resource in tons per unit
        amount *= airDensity / 1000 / resourceDensity;
        this.part.RequestResource(Resource, -amount);
    }

    private bool isUnderwater()
    {
        var body = this.part.vessel.mainBody;
        return body.ocean && FlightGlobals.getAltitudeAtPos(this.part.transform.position, body) < 0;
    }
}
