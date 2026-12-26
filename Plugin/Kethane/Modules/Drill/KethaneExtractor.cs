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
    public class KethaneExtractor : PartModule, IResourceConsumer
    {
        public class Resource
        {
            public string Name { get; private set; }
            public float Rate { get; private set; }

            public Resource(ConfigNode node)
            {
                Name = node.GetValue("Name");
                Rate = (float)Misc.Parse(node.GetValue("Rate"), 0.0);
            }
        }

        private class DefaultExtractorAnimator : IExtractorAnimator
        {
            public ExtractorState CurrentState { get; private set; }
            public void Deploy() { CurrentState = ExtractorState.Deployed; }
            public void Retract() { CurrentState = ExtractorState.Retracted; }

            public DefaultExtractorAnimator()
            {
                CurrentState = ExtractorState.Retracted;
            }
        }

        private const string groupName = "KethaneDrill";
        private const string groupTitle = "#autoLOC_Kethane_Drill_Group";

        private IExtractorAnimator animator;
        // only this one can stop turning while it is deployed
        private KethaneDrillAnimator drillAnimator;

        private List<Resource> resources;

        [KSPField(isPersistant = false)]
        public float PowerConsumption;

        // extra yield per engineer level (an engineer without stars is level 1)
        [KSPField(isPersistant = false)]
        public float SpecialistBonus = 0.05f;

        [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_Status", groupName = groupName, groupDisplayName = groupTitle)]
        public string Status;

        [KSPField(isPersistant = false, guiActive = false, guiName = "#autoLOC_Kethane_Drill_ExtractionRate", guiFormat = "F2", guiUnits = "/s", groupName = groupName, groupDisplayName = groupTitle)]
        public float ExtractionRate;

        // deployed, but switched off by the player
        [KSPField(isPersistant = true)]
        public bool IsStopped;

        [KSPField(isPersistant = false)]
        public string HeadTransform;

        [KSPField(isPersistant = false)]
        public string TailTransform;

        [KSPField(isPersistant = false)]
        public float HeadOffset;

        [KSPField(isPersistant = false)]
        public float TailOffset;

        public string configString;

        private Transform headTransform;
        private Transform tailTransform;

        private KethaneParticleEmitter[] emitters = new KethaneParticleEmitter[0];

        // what the deployed drill is doing, for the status field
        private string drillStatus;

        public override void OnStart(PartModule.StartState state)
        {
            this.part.force_activate();
            animator = part.Modules.OfType<IExtractorAnimator>().FirstOrDefault();

            drillAnimator = animator as KethaneDrillAnimator;

            if (animator == null)
            {
                animator = new DefaultExtractorAnimator();
            }
            else
            {
                Events["DeployDrill"].guiActiveEditor = true;
                Events["RetractDrill"].guiActiveEditor = true;
            }

            headTransform = this.part.FindModelTransform(HeadTransform);
            tailTransform = this.part.FindModelTransform(TailTransform);

            if (state == StartState.Editor) { return; }

            emitters = part.Modules.OfType<KethaneParticleEmitter>().ToArray();
        }

        public override void OnLoad(ConfigNode config)
        {
            if (this.configString == null)
            {
                this.configString = config.ToString();
            }
            config = Misc.Parse(configString).GetNode("MODULE");

            resources = config.GetNodes("Resource").Select(n => new Resource(n)).ToList();
        }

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

        private bool canStop()
        {
            return drillAnimator != null && drillAnimator.CurrentState == ExtractorState.Deployed;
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

        public override string GetModuleDisplayName()
        {
            return Texts.Get("Drill_Group");
        }

        public override string GetInfo()
        {
            return String.Concat(resources.Select(r => Texts.Format("Drill_Rate", Texts.ResourceName(r.Name), r.Rate.ToString("F2")) + "\n").ToArray())
                + Texts.Format("Drill_Power", PowerConsumption.ToString("F2"))
                + "\n"
                + PartExtensions.GetSpecialistInfo(SpecialistBonus);
        }

        public List<PartResourceDefinition> GetConsumedResources()
        {
            return PartExtensions.GetDefinitions(PowerConsumption > 0 ? "ElectricCharge" : null);
        }

        public void Update()
        {
            // not started yet
            if (animator == null) { return; }

            var state = animator.CurrentState;
            var retracted = (state == ExtractorState.Retracted);
            var deployed = (state == ExtractorState.Deployed);
            if (Events["DeployDrill"].active != retracted || Events["RetractDrill"].active != deployed)
            {
                Events["DeployDrill"].active = retracted;
                Events["RetractDrill"].active = deployed;
                Fields["ExtractionRate"].guiActive = deployed;
                MonoUtilities.RefreshPartContextWindow(part);
            }
            var canStart = canStop() && IsStopped;
            var canStopNow = canStop() && !IsStopped;
            if (Events["StartDrill"].active != canStart || Events["StopDrill"].active != canStopNow)
            {
                Events["StartDrill"].active = canStart;
                Events["StopDrill"].active = canStopNow;
                MonoUtilities.RefreshPartContextWindow(part);
            }
            if (drillAnimator != null) { drillAnimator.IsPaused = IsStopped; }

            Status = canStart ? Texts.Get("Drill_Stopped") : deployed && drillStatus != null ? drillStatus : Texts.Get("Drill_" + state);

            if (!HighLogic.LoadedSceneIsFlight) { return; }

            RaycastHit hitInfo = default(RaycastHit);
            var hit = !retracted && !canStart && raycastGround(out hitInfo);
            var gas = hit && deployed && isOverDeposit();

            foreach (var emitter in emitters)
            {
                if (hit)
                {
                    emitter.Position = hitInfo.point;
                    emitter.Direction = tailTransform.position - headTransform.position;
                    emitter.Rate = 20;
                }
                emitter.Emit = emitter.Label == "gas" ? gas : hit;
            }
        }

        public override void OnFixedUpdate()
        {
            ExtractionRate = 0;
            drillStatus = null;
            if (animator == null || animator.CurrentState != ExtractorState.Deployed || IsStopped) { return; }

            RaycastHit hitInfo;
            if (!raycastGround(out hitInfo))
            {
                drillStatus = Texts.Get("Drill_NoGround");
                return;
            }

            double energyRequest = this.PowerConsumption * TimeWarp.fixedDeltaTime;
            double energyRatio = energyRequest > 0 ? this.part.RequestResource("ElectricCharge", energyRequest) / energyRequest : 1;
            var bonus = part.GetSpecialistFactor("DrillSkill", SpecialistBonus);

            var cell = getCellUnder();
            var foundDeposit = false;
            double extracted = 0;

            foreach (var resource in resources)
            {
                var bodyResources = getBodyResources(resource.Name);
                if (bodyResources == null) { continue; }

                var deposit = bodyResources.GetQuantity(cell);
                if (deposit == null || deposit.Value <= 0) { continue; }
                foundDeposit = true;

                double amount = TimeWarp.fixedDeltaTime * resource.Rate * bonus * energyRatio;
                amount = Math.Min(amount, deposit.Value);
                extracted += bodyResources.Extract(cell, -this.part.RequestResource(resource.Name, -amount));
            }

            ExtractionRate = (float)(extracted / TimeWarp.fixedDeltaTime);
            drillStatus = !foundDeposit ? Texts.Get("Drill_NoDeposit")
                : energyRatio <= 0 ? Texts.Get("NoPower")
                : extracted <= 0 ? Texts.Get("Drill_TanksFull")
                : Texts.Get("Drill_Drilling");
        }

        // For the time the vessel was away: the same work as in OnFixedUpdate.
        internal void AddWork(AwayWork work)
        {
            RaycastHit hitInfo;
            if (animator == null || animator.CurrentState != ExtractorState.Deployed || IsStopped || !raycastGround(out hitInfo)) { return; }

            var bonus = part.GetSpecialistFactor("DrillSkill", SpecialistBonus);
            var cell = getCellUnder();
            foreach (var resource in resources)
            {
                var bodyResources = getBodyResources(resource.Name);
                var deposit = bodyResources != null ? bodyResources.GetQuantity(cell) : null;
                if (deposit == null || deposit.Value <= 0) { continue; }

                var process = work.AddProcess();
                process.Add(work.GetDeposit(bodyResources, cell, deposit.Value), -resource.Rate * bonus);
                process.Add(work.GetStore(part, resource.Name), resource.Rate * bonus);
                if (!CheatOptions.InfiniteElectricity)
                {
                    process.Add(work.GetStore(part, "ElectricCharge"), -PowerConsumption / resources.Count);
                }
            }
        }

        private bool isOverDeposit()
        {
            var cell = getCellUnder();
            foreach (var resource in resources)
            {
                var bodyResources = getBodyResources(resource.Name);
                if (bodyResources != null && bodyResources.GetQuantity(cell) > 0) { return true; }
            }
            return false;
        }

        // the cell under the drill itself, not under the middle of the vessel
        private Cell getCellUnder()
        {
            return MapOverlay.GetCellUnder(this.vessel.mainBody, this.part.transform.position);
        }

        private IBodyResources getBodyResources(string resourceName)
        {
            if (KethaneData.Current == null) { return null; }
            var data = KethaneData.Current.GetBodyData(resourceName, this.vessel.mainBody);
            return data != null ? data.Resources : null;
        }

        private bool raycastGround(out RaycastHit hitInfo)
        {
            var mask = 1 << 15;
            var direction = headTransform.position - tailTransform.position;
            return Physics.Raycast(tailTransform.position - direction.normalized * TailOffset, direction, out hitInfo, direction.magnitude + HeadOffset + TailOffset, mask);
        }
    }
}
