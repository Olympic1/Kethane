using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Kethane.Utilities;

namespace Kethane.Deposits;

/// <summary>
/// The resources from the KethaneResource nodes in the configs.
/// </summary>
public class KethaneController
{
    private static IEnumerable<ResourceDefinition> resourceDefinitions = null;

    public static IEnumerable<ResourceDefinition> ResourceDefinitions
    {
        get
        {
            if (resourceDefinitions == null)
            {
                resourceDefinitions = loadResourceDefinitions();
            }
            return resourceDefinitions;
        }
    }

    private static IEnumerable<ResourceDefinition> loadResourceDefinitions()
    {
        var defs = new SortedDictionary<String, ResourceDefinition>();

        foreach (var definition in GameDatabase.Instance.GetConfigNodes("KethaneResource").Select(TryLoadResourceDefinition).Where(d => d != null))
        {
            if (!PartResourceLibrary.Instance.resourceDefinitions.Contains(definition.Resource))
            {
                Log.Warning(String.Format("{0} is an unknown resource, ignoring", definition.Resource));
            }
            else if (defs.ContainsKey(definition.Resource))
            {
                Log.Warning(String.Format("Duplicate definition for {0}, ignoring", definition.Resource));
            }
            else
            {
                defs[definition.Resource] = definition;
            }
        }

        Log.Info(String.Format("Loaded {0} resource definitions", defs.Count));
        return new ReadOnlyCollection<ResourceDefinition>(defs.Values.ToArray());
    }

    private static ResourceDefinition TryLoadResourceDefinition(ConfigNode node)
    {
        try
        {
            return new ResourceDefinition(node);
        }
        catch (Exception e)
        {
            Log.Error(String.Format("Error loading resource definition:\n\n{0}", e));
            return null;
        }
    }
}
