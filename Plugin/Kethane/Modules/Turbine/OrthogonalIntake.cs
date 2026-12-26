using System;
using System.Linq;

namespace Kethane.Modules.Turbine
{
    public class OrthogonalIntake : PartModule
    {
        [KSPField(isPersistant = false)]
        public string Resource;

        [KSPField(isPersistant = false)]
        public float BaseFlowRate;

        [KSPField(isPersistant = false)]
        public float PowerFlowRate;

        [KSPField(isPersistant = false)]
        public float SpeedFlowRate;

        [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_IntakeFlowRate", guiFormat = "F1", guiUnits = "L/s")]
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

            double amount = BaseFlowRate;

            double throttle = engine != null && engine.maxThrust > 0 ? engine.finalThrust / engine.maxThrust : 0;
            amount += throttle * PowerFlowRate;

            double airSpeed = this.part.vessel.srf_velocity.magnitude;
            amount += airSpeed * SpeedFlowRate;

            amount = Math.Max(amount, 0);
            AirFlow = (float)(amount * 1000);

            amount *= TimeWarp.fixedDeltaTime;
            amount *= airDensity / resourceDensity;
            this.part.RequestResource(Resource, -amount);
        }
    }
}
