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
    public class KethaneGenerator : PartModule, IResourceConsumer
    {
        private const string groupName = "KethaneGenerator";
        private const string groupTitle = "#autoLOC_Kethane_Generator_Group";

        [KSPField(isPersistant = false)]
        public float KethaneRate;

        [KSPField(isPersistant = false)]
        public float PowerRate;

        [KSPField(isPersistant = false)]
        public float XenonMassRatio;

        [KSPField(isPersistant = false)]
        public float MaxEmission;

        [KSPField(isPersistant = false)]
        public float MinEmission;

        [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_Generator_Output", guiFormat = "P1", groupName = groupName, groupDisplayName = groupTitle)]
        public double Output;

        [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_Status", groupName = groupName, groupDisplayName = groupTitle)]
        public string Status = "";

        [KSPField(isPersistant = true)]
        public bool Enabled;

        private AnimationState[] fanStates;
        private AnimationState[] slatStates;

        private KethaneParticleEmitter exhaustEmitter;
        // the emitter's configured position/direction, in part space
        private Vector3 exhaustPosition;
        private Vector3 exhaustDirection;

        private TimedMovingAverage output = new TimedMovingAverage(3);
        private TimedMovingAverage fanSpeed = new TimedMovingAverage(1);
        private Func<double, double> logistic = x => (1 / (Math.Exp(15 * x - 10.5) + 1));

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

        public override void OnStart(PartModule.StartState state)
        {
            if (state == StartState.Editor) { return; }
            this.part.force_activate();

            fanStates = this.part.SetUpAnimation("generatorFan_anim");
            slatStates = this.part.SetUpAnimation("generatorSlats_anim");

            foreach (var fanState in fanStates)
            {
                fanState.wrapMode = WrapMode.Loop;
            }

            exhaustEmitter = part.Modules.OfType<KethaneParticleEmitter>().FirstOrDefault(e => e.Label == "exhaust");
            if (exhaustEmitter != null)
            {
                exhaustPosition = exhaustEmitter.position;
                exhaustDirection = exhaustEmitter.direction;
            }
        }

        public override void OnUpdate()
        {
            Events["Enable"].active = !Enabled;
            Events["Disable"].active = Enabled;

            if (exhaustEmitter != null)
            {
                // the particle systems work in world space
                var t = part.transform;
                exhaustEmitter.Position = t.TransformPoint(exhaustPosition);
                exhaustEmitter.Direction = t.TransformDirection(exhaustDirection);
                exhaustEmitter.Emit = Output > 0;
                exhaustEmitter.Rate = (float)((MinEmission + MaxEmission) / 2 * Output);
            }

            foreach (var state in fanStates)
            {
                state.speed = (float) fanSpeed.Average * 2f;
            }

            foreach (var state in slatStates)
            {
                state.normalizedTime = Mathf.Clamp01(state.normalizedTime);
                state.speed = (Output > 0 ? -1 : 1);
            }
        }

        public override void OnFixedUpdate()
        {
			double amount, maxAmount;
			part.GetConnectedResourceTotals("ElectricCharge", out amount, out maxAmount);
            // no storage at all counts as full, so the generator idles
            // instead of computing with NaN
            var fill = maxAmount > 0 ? amount / maxAmount : 1;
            var demand = (Enabled ? logistic(fill) : 0);

            if (demand < 0.1f) { demand = 0; }
            var wanted = demand > 0;

            // in time warp one step can yield more than the batteries hold;
            // don't burn Kethane for what would be lost
            var fullStep = PowerRate * TimeWarp.fixedDeltaTime;
            if (fullStep > 0) { demand = Math.Min(demand, (maxAmount - amount) / fullStep); }

            var pressure = FlightGlobals.getStaticPressure(part.transform.position);
            fanSpeed.Update(TimeWarp.fixedDeltaTime, demand * (2 * pressure) / (pressure * pressure + 1));

            var pressureEfficiencyFactor = 0.5f;
            double kethaneDemand = demand * KethaneRate * TimeWarp.fixedDeltaTime / (1 + fanSpeed.Average * pressure * pressureEfficiencyFactor);

            double kethaneDrawn = part.TakeResource("Kethane", kethaneDemand);
            output.Update(TimeWarp.fixedDeltaTime, kethaneDemand > 0 ? demand * kethaneDrawn / kethaneDemand : 0);

            part.RequestResource("XenonGas", -kethaneDrawn * xenonRatio());

            Output = output.Average;
            Status = !Enabled ? Texts.Get("Off") : !wanted ? Texts.Get("Generator_Idle") : kethaneDrawn > 0 ? Texts.Get("Generator_Running") : Texts.Format("Generator_NoFuel", Texts.ResourceName("Kethane"));
            part.RequestResource("ElectricCharge", -Output * PowerRate * TimeWarp.fixedDeltaTime);
        }

        // For the time the vessel was away: about the same work as in
        // OnFixedUpdate, as far as there is use for the charge.
        internal void AddWork(AwayWork work)
        {
            if (!Enabled) { return; }

            var pressure = FlightGlobals.getStaticPressure(part.transform.position);
            var rate = KethaneRate / (1 + pressure * pressure / (pressure * pressure + 1));
            var process = work.AddProcess();
            if (!PartExtensions.IsFree("Kethane"))
            {
                process.Add(work.GetStore(part, "Kethane"), -rate);
            }
            process.Add(work.GetStore(part, "ElectricCharge"), PowerRate);
            process.Add(work.GetStore(part, "XenonGas"), rate * xenonRatio(), true);
        }

        public override string GetInfo()
        {
            return Texts.Format("Generator_Info", Texts.ResourceName("Kethane"), KethaneRate.ToString("F1"), PowerRate.ToString("F1"), Texts.ResourceName("XenonGas"), (KethaneRate * xenonRatio()).ToString("F2"));
        }

        // units of xenon per unit of Kethane
        private double xenonRatio()
        {
            var library = PartResourceLibrary.Instance;
            return XenonMassRatio * library.GetDefinition("Kethane").density / library.GetDefinition("XenonGas").density;
        }

        public override string GetModuleDisplayName()
        {
            return Texts.Get("Generator_Group");
        }

        public List<PartResourceDefinition> GetConsumedResources()
        {
            return PartExtensions.GetDefinitions("Kethane");
        }
    }
}
