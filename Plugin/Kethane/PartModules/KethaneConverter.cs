using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Kethane.PartModules
{
    public class KethaneConverter : PartModule, IResourceConsumer
    {
        private struct ResourceRate
        {
            public String Resource { get; private set; }
            public double Rate { get; private set; }
            public bool Optional { get; private set; }

            public ResourceRate(String resource, double rate) : this(resource, rate, false) { }

            public ResourceRate(String resource, double rate, bool optional)
                : this()
            {
                Resource = resource;
                Rate = rate;
                Optional = optional;
            }

            public static ResourceRate operator *(ResourceRate rate, double multiplier)
            {
                return new ResourceRate(rate.Resource, rate.Rate * multiplier, rate.Optional);
            }
        }

        private const string groupName = "KethaneConverter";
        private const string groupTitle = "Kethane Converter";

        [KSPField(isPersistant = false)]
        public bool AlwaysActive;

        [KSPField(isPersistant = false)]
        public String Label;

        [KSPField(isPersistant = false)]
        public float HeatProduction;

        // extra speed per engineer level (an engineer without stars is level 1)
        [KSPField(isPersistant = false)]
        public float SpecialistBonus = 0.05f;

        [KSPField(isPersistant = false, guiActive = true, guiName = "Converter", groupName = groupName, groupDisplayName = groupTitle)]
        public string Status = "";

        [KSPField(isPersistant = true)]
        public bool IsEnabled;

        public string configString;

        private ResourceRate[] inputRates;
        private ResourceRate[] outputRates;

        private HeatSinkAnimator heatsink;

        private Dictionary<string, double> resourceActivity = new Dictionary<string, double>();

        public Dictionary<string, double> ResourceActivity
        {
            get { return new Dictionary<string, double>(resourceActivity); }
        }

        [KSPEvent(guiActive = true, guiName = "Activate Converter", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void ActivateConverter()
        {
            IsEnabled = true;
        }

        [KSPEvent(guiActive = true, guiName = "Deactivate Converter", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
        public void DeactivateConverter()
        {
            IsEnabled = false;
        }

        [KSPAction("Activate Converter")]
        public void ActivateConverterAction(KSPActionParam param)
        {
            ActivateConverter();
        }

        [KSPAction("Deactivate Converter")]
        public void DeactivateConverterAction(KSPActionParam param)
        {
            DeactivateConverter();
        }

        [KSPAction("Toggle Converter")]
        public void ToggleConverterAction(KSPActionParam param)
        {
            IsEnabled = !IsEnabled;
        }

        public override string GetModuleDisplayName()
        {
            return groupTitle;
        }

        public List<PartResourceDefinition> GetConsumedResources()
        {
            return PartExtensions.GetDefinitions(inputRates.Select(r => r.Resource).ToArray());
        }

        public override string GetInfo()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Label);
            if (HeatProduction > 0)
            {
                sb.AppendFormat("<b>Waste heat production:</b> {0:F1}", HeatProduction);
                sb.AppendLine();
            }
            getRateGroupInfo(sb, "Inputs", inputRates);
            getRateGroupInfo(sb, "Outputs", outputRates);
            sb.Append(PartExtensions.GetSpecialistInfo(SpecialistBonus).TrimStart('\n'));
            return sb.ToString();
        }

        private static void getRateGroupInfo(StringBuilder sb, String heading, IEnumerable<ResourceRate> rates)
        {
            sb.Append("<b><color=#99ff00ff>");
            sb.Append(heading);
            sb.AppendLine(":</color></b>");
            foreach (var rate in rates)
            {
                sb.AppendFormat("- <b>{0}</b>: {1:N2}/s", rate.Resource, rate.Rate);
                if (rate.Optional) {
                    sb.Append(" (optional)");
                }
                sb.AppendLine();
            }
        }

        public override void OnLoad(ConfigNode config)
        {
            if (this.configString == null)
            {
                this.configString = config.ToString();
            }

            loadConfig();
        }

        private void loadConfig()
        {
            ConfigNode config = Misc.Parse(configString).GetNode("MODULE");
            var definitions = PartResourceLibrary.Instance.resourceDefinitions;

            inputRates = loadRates(config.GetNode("InputRates")).ToArray();
            var inputMassRate = inputRates.Sum(p => p.Rate * definitions[p.Resource].density);

            var outRates = loadRates(config.GetNode("OutputRatios")).ToList();
            var reqOutRates = outRates.Where(r => !r.Optional).Select(r => r * (inputMassRate / definitions[r.Resource].density)).GroupBy(r => r.Resource).Select(g => new ResourceRate(g.Key, g.Sum(r => r.Rate), false));
            var optOutRates = outRates.Where(r => r.Optional).Select(r => r * (inputMassRate / definitions[r.Resource].density)).GroupBy(r => r.Resource).Select(g => new ResourceRate(g.Key, g.Sum(r => r.Rate), true));

            outputRates = reqOutRates.Concat(optOutRates).Concat(loadRates(config.GetNode("OutputRates"))).ToArray();

            if (Label == null)
            {
                Label = String.Join("/", outputRates.Select(r => r.Resource).ToArray());
            }
        }

        private static IEnumerable<ResourceRate> loadRates(ConfigNode config)
        {
            if (config == null) { yield break; }

            foreach (var entry in config.values.Cast<ConfigNode.Value>())
            {
                var name = entry.name;
                bool optional = name.EndsWith("*");
                if (optional)
                {
                    name = name.Substring(0, name.Length - 1);
                }
                var rate = Misc.Parse(entry.value, 0.0);
                if (PartResourceLibrary.Instance.GetDefinition(name) != null && rate > 0)
                {
                    yield return new ResourceRate(name, rate, optional);
                }
            }
        }

        public override void OnStart(PartModule.StartState state)
        {
            loadConfig();

            Actions["ActivateConverterAction"].guiName = Events["ActivateConverter"].guiName = String.Format("Activate {0} Converter", Label);
            Actions["DeactivateConverterAction"].guiName = Events["DeactivateConverter"].guiName = String.Format("Deactivate {0} Converter", Label);
            Actions["ToggleConverterAction"].guiName = String.Format("Toggle {0} Converter", Label);

            Events["ActivateConverter"].guiActive = Events["DeactivateConverter"].guiActive = !AlwaysActive;

            Fields["Status"].guiName = Label;

            if (state == StartState.Editor) { return; }
            heatsink = this.part.Modules.OfType<HeatSinkAnimator>().FirstOrDefault();
            this.part.force_activate();
        }

        public override void OnUpdate()
        {
            Events["ActivateConverter"].active = !IsEnabled;
            Events["DeactivateConverter"].active = IsEnabled;
        }

		// When not pulling, KSP already returns the free space (and not the
		// stored amount) in amount, so this is right for outputs too.
		double ResourceCapacity(ResourceRate r)
		{
			// inputs are free with the cheats, even with empty tanks or batteries
			if (r.Rate > 0 && PartExtensions.IsFree(r.Resource))
			{
				return double.PositiveInfinity;
			}
			double amount, maxAmount;
			part.GetConnectedResourceTotals(r.Resource, out amount, out maxAmount, r.Rate > 0);
			return amount;
		}

        public override void OnFixedUpdate()
        {
            resourceActivity.Clear();
            if (!IsEnabled && !AlwaysActive)
            {
                Status = "Off";
                return;
            }

            // An engineer speeds up the process, but not the power draw.
            var speed = part.GetSpecialistFactor("ConverterSkill", SpecialistBonus) * TimeWarp.fixedDeltaTime;

            // the scarcest input or fullest output sets the pace
            double ratio = 1;
            string limit = null;
            foreach (var rate in inputRates)
            {
                if (rate.Optional) { continue; }
                limitRatio(rate, timeStep(rate, speed), "No {0}", ref ratio, ref limit);
            }
            foreach (var rate in outputRates)
            {
                if (rate.Optional) { continue; }
                limitRatio(rate, -speed, "{0} Full", ref ratio, ref limit);
            }

            var heatRequest = (float)ratio * HeatProduction * TimeWarp.fixedDeltaTime;
            if (heatsink != null && heatRequest > 0)
            {
                var cooling = heatsink.AddHeat(heatRequest) / heatRequest;
                ratio *= cooling;
                if (cooling < 0.99f) { limit = "Overheated"; }
            }

            foreach (var rate in inputRates)
            {
                resourceActivity[rate.Resource] = this.part.TakeResource(rate.Resource, rate.Rate * timeStep(rate, speed) * ratio);
            }
            foreach (var rate in outputRates)
            {
                resourceActivity[rate.Resource] = this.part.RequestResource(rate.Resource, -rate.Rate * speed * ratio);
            }

            Status = ratio <= 0.001 ? limit
                : limit == "Overheated" ? String.Format("Cooling ({0:P0})", ratio)
                : String.Format("Running ({0:P0})", ratio);
        }

        private static double timeStep(ResourceRate rate, double speed)
        {
            return rate.Resource == "ElectricCharge" ? TimeWarp.fixedDeltaTime : speed;
        }

        private void limitRatio(ResourceRate rate, double time, string message, ref double ratio, ref string limit)
        {
            var available = ResourceCapacity(rate * time) / Math.Abs(rate.Rate * time);
            if (available < ratio)
            {
                ratio = Math.Max(0, available);
                limit = String.Format(message, rate.Resource);
            }
        }
    }
}
