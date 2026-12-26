using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits.Generators;
using Kethane.Utilities;

namespace Kethane.Deposits;

/// <summary>
/// One resource on all bodies, with the generator that made its deposits. The generator is saved too, so that an
/// existing game keeps its deposits when the config changes.
/// </summary>
public class ResourceData
{
    private IResourceGenerator generator;
    private ConfigNode generatorNode;

    private Dictionary<CelestialBody, BodyResourceData> bodies = new Dictionary<CelestialBody, BodyResourceData>();

    protected ResourceData(IResourceGenerator generator, ConfigNode generatorNode, IDictionary<CelestialBody, BodyResourceData> bodies)
    {
        this.generator = generator;
        this.generatorNode = generatorNode;
        this.bodies = new Dictionary<CelestialBody, BodyResourceData>(bodies);
    }

    public BodyResourceData this[CelestialBody body]
    {
        get { return bodies[body]; }
    }

    public BodyResourceData TryGetBody(CelestialBody body)
    {
        BodyResourceData data;
        return bodies.TryGetValue(body, out data) ? data : null;
    }

    public void ResetBodyData(CelestialBody body)
    {
        bodies[body] = BodyResourceData.Load(generator, body, null);
    }

    public static ResourceData Load(ResourceDefinition resource, ConfigNode resourceNode)
    {
        var bodyResources = new Dictionary<CelestialBody, BodyResourceData>();

        var generatorNode = resourceNode.GetNode("Generator") ?? resource.Generator;
        var generator = createGenerator(generatorNode.CreateCopy());
        if (generator == null)
        {
            Log.Warning("Defaulting to empty generator for " + resource.Resource);
            generator = new EmptyResourceGenerator();
        }

        var bodyNodes = resourceNode.GetNodes("Body");

        foreach (var body in FlightGlobals.Bodies)
        {
            var bodyNode = bodyNodes.FirstOrDefault(n => n.GetValue("Name") == body.name);
            bodyResources[body] = BodyResourceData.Load(generator, body, bodyNode);
        }

        return new ResourceData(generator, generatorNode, bodyResources);
    }

    public void Save(ConfigNode resourceNode)
    {
        resourceNode.AddNode(generatorNode);

        foreach (var body in bodies)
        {
            var bodyNode = new ConfigNode("Body");
            bodyNode.AddValue("Name", body.Key.name);
            body.Value.Save(bodyNode);
            resourceNode.AddNode(bodyNode);
        }
    }

    private static IResourceGenerator createGenerator(ConfigNode generatorNode)
    {
        var name = generatorNode.GetValue("name");
        if (name == null) { Log.Error("Could not find generator name"); return null; }

        System.Reflection.ConstructorInfo constructor = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                constructor = assembly.GetTypes()
                    .Where(t => t.Name == name)
                    .Where(t => t.GetInterfaces().Contains(typeof(IResourceGenerator)))
                    .Select(t => t.GetConstructor(new Type[] { typeof(ConfigNode) }))
                    .FirstOrDefault(c => c != null);

                if (constructor != null) { break; }
            }
            catch (Exception e)
            {
                Log.Warning("Error inspecting assembly '" + assembly.GetName().Name + "': \n" + e);
            }
        }

        if (constructor == null) { Log.Error("Could not find appropriate constructor for " + name); return null; }

        try
        {
            return (IResourceGenerator)constructor.Invoke(new object[] { generatorNode });
        }
        catch (Exception e)
        {
            Log.Error("Could not instantiate " + name + ":\n" + e);
            return null;
        }
    }
}
