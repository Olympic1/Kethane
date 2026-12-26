namespace Kethane;

/// <summary>
/// Makes or loads the deposits of a body. Found by its class name, which is the name in the Generator node; it
/// needs a constructor with that ConfigNode. Stays in the namespace Kethane, for other mods.
/// </summary>
public interface IResourceGenerator
{
    IBodyResources Load(CelestialBody body, ConfigNode node);
}
