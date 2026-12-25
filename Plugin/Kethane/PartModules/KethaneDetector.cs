using Kethane.UserInterface;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using Kethane.VesselModules;

namespace Kethane.PartModules
{
    public class KethaneDetector : PartModule, IResourceConsumer
    {
        private const string groupName = "KethaneDetector";
        private const string groupTitle = "#autoLOC_Kethane_Detector_Group";

        public static bool ScanningSound
        {
            get { return Misc.Parse(SettingsManager.GetValue("ScanningSound"), true); }
            set { SettingsManager.SetValue("ScanningSound", value); }
        }

        [KSPField(isPersistant = false)]
        public float DetectingPeriod;

        [KSPField(isPersistant = false)]
        public float DetectingHeight;

        [KSPField(isPersistant = false)]
        public float PowerConsumption;

        [KSPField(isPersistant = true)]
        public bool IsDetecting;

        public string configString;

        internal List<string> resources;
		internal KethaneProtoDetector scanner;

        [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Detector_Activate", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void EnableDetection()
        {
            SetDetecting(true);
        }

        private void SetDetecting(bool detecting)
        {
            IsDetecting = detecting;
			if (scanner != null) {
				scanner.IsDetecting = IsDetecting;
			}
			// the resource map follows the detectors of the active vessel
			if (vessel != null && vessel == FlightGlobals.ActiveVessel) {
				MapOverlay.OnScanningChanged(vessel.FindPartModulesImplementing<KethaneDetector>().Any(d => d.IsDetecting));
			}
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

        [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_Status", groupName = groupName, groupDisplayName = groupTitle)]
        public string Status;

        public override string GetModuleDisplayName()
        {
            return Texts.Get("Detector_Group");
        }

        public List<PartResourceDefinition> GetConsumedResources()
        {
            return PartExtensions.GetDefinitions(PowerConsumption > 0 ? "ElectricCharge" : null);
        }

        public override string GetInfo()
        {
            return Texts.Format("Detector_Info", DetectingHeight.ToString("N0"), PowerConsumption.ToString("F2"), DetectingPeriod.ToString("F2"), String.Join(", ", resources.Select(Texts.ResourceName).ToArray()));
        }

        public override void OnStart(PartModule.StartState state)
        {
            if (state == StartState.Editor) { return; }
            this.part.force_activate();
        }

        public override void OnLoad(ConfigNode config)
        {
            if (this.configString == null)
            {
                this.configString = config.ToString();
            }

            config = Misc.Parse(configString).GetNode("MODULE");

            resources = config.GetNodes("Resource").Select(n => n.GetValue("Name")).ToList();
            if (resources.Count == 0)
            {
                resources = KethaneController.ResourceDefinitions.Select(r => r.Resource).ToList();
            }
        }

        public override void OnUpdate()
        {
            Events["EnableDetection"].active = !IsDetecting;
            Events["DisableDetection"].active = IsDetecting;
            Events["EnableSounds"].active = !ScanningSound;
            Events["DisableSounds"].active = ScanningSound;

            if (vessel.getTrueAltitude() <= this.DetectingHeight)
            {
                if (IsDetecting && scanner != null)
                {
                    Status = scanner.powerRatio > 0 ? Texts.Get("Detector_Active") : Texts.Get("NoPower");
                }
                else
                {
                    Status = Texts.Get("Detector_Idle");
                }
            }
            else
            {
                Status = Texts.Get("Detector_OutOfRange");
            }

            foreach (var animator in part.Modules.OfType<IDetectorAnimator>())
            {
                animator.IsDetecting = IsDetecting;
				if (scanner != null) {
					animator.PowerRatio = (float) scanner.powerRatio;
				} else {
					animator.PowerRatio = 0;
				}
            }
        }
    }
}
