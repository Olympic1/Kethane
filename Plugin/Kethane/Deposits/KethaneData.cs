using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Windows.Map;
using UnityEngine;

namespace Kethane.Deposits
{
	[KSPScenario(ScenarioCreationOptions.AddToAllGames,
				 GameScenes.SPACECENTER, GameScenes.FLIGHT,
				 GameScenes.TRACKSTATION)]
    public class KethaneData : ScenarioModule
    {
        public const int GridLevel = 5;

        public static KethaneData Current { get; private set; }

        private Dictionary<string, ResourceData> resources = new Dictionary<string, ResourceData>();

        public ResourceData this[string resourceName]
        {
            get { return resources[resourceName]; }
        }

        // Safe lookup for names that come from part configs: returns null
        // instead of throwing when the resource or body is unknown.
        public BodyResourceData GetBodyData(string resourceName, CelestialBody body)
        {
            ResourceData data;
            if (resourceName == null || body == null || !resources.TryGetValue(resourceName, out data))
            {
                return null;
            }
            return data.TryGetBody(body);
        }

        public void ResetGeneratorConfig(ResourceDefinition resource)
        {
            resources[resource.Resource] = Deposits.ResourceData.Load(resource, new ConfigNode());
        }

        public override void OnLoad(ConfigNode config)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();

            resources.Clear();

            var resourceNodes = config.GetNodes("Resource");

            foreach (var resource in KethaneController.ResourceDefinitions)
            {
                var resourceName = resource.Resource;
                var resourceNode = resourceNodes.FirstOrDefault(n => n.GetValue("Resource") == resourceName) ?? new ConfigNode();
                resources[resourceName] = Deposits.ResourceData.Load(resource, resourceNode);
            }

            timer.Stop();
            Debug.Log(String.Format("[Kethane] Deposits loaded ({0}ms)", timer.ElapsedMilliseconds));
			if (MapOverlay.Instance != null) {
				MapOverlay.Instance.ClearBody ();
			}
        }

        public override void OnSave(ConfigNode configNode)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();

            configNode.AddValue("Version", System.Diagnostics.FileVersionInfo.GetVersionInfo(System.Reflection.Assembly.GetExecutingAssembly().Location).ProductVersion);

            foreach (var resource in resources)
            {
                var resourceNode = new ConfigNode("Resource");
                resourceNode.AddValue("Resource", resource.Key);
                resource.Value.Save(resourceNode);
                configNode.AddNode(resourceNode);
            }

            timer.Stop();
            Debug.Log(String.Format("[Kethane] Deposits saved ({0}ms)", timer.ElapsedMilliseconds));
        }

		public override void OnAwake ()
		{
			Current = this;
		}

		void OnDestroy ()
		{
			// the next scene's instance may already be there
			if (Current == this) {
				Current = null;
			}
		}
    }
}
