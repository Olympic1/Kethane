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

        // in degrees; 0 only scans the cell right below the detector
        [KSPField(isPersistant = false)]
        public float FieldOfView;

        [KSPField(isPersistant = false)]
        public float PowerConsumption;

        [KSPField(isPersistant = true)]
        public bool IsDetecting;

        public string configString;

        internal List<string> resources;
		internal KethaneProtoDetector scanner;

        private float nextWidthUpdate;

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

        [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_Detector_Width", groupName = groupName, groupDisplayName = groupTitle)]
        public string ScanWidth;

        [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_Detector_BestAltitude", groupName = groupName, groupDisplayName = groupTitle)]
        public string BestAltitude;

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
            return Texts.Format("Detector_Info", DetectingHeight.ToString("N0"), PowerConsumption.ToString("F2"), FieldOfView.ToString("0.#"), String.Join(", ", resources.Select(Texts.ResourceName).ToArray()));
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

            var altitude = vessel.getTrueAltitude();
            updateScanWidth(altitude);
            if (altitude <= this.DetectingHeight)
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

        private void updateScanWidth(double altitude)
        {
            // often enough to read, and no new texts in every frame
            if (Time.unscaledTime < nextWidthUpdate) { return; }
            nextWidthUpdate = Time.unscaledTime + 0.5f;

            Fields["ScanWidth"].guiActive = Fields["BestAltitude"].guiActive = FieldOfView > 0;
            if (FieldOfView <= 0) { return; }

            var radius = vessel.mainBody.Radius;
            var width = altitude <= DetectingHeight ? 2 * radius * ScanArea.GetHalfAngle(radius, altitude, FieldOfView) : 0;
            ScanWidth = Texts.Format("Kilometres", (width / 1000).ToString(width < 10000 ? "F1" : "F0"));
            BestAltitude = Texts.Format("Kilometres", (ScanArea.GetBestAltitude(radius, DetectingHeight, FieldOfView) / 1000).ToString("F0"));
        }
    }
}
