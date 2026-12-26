using GeodesicGrid;

namespace Kethane;

/// <summary>
/// The deposits of one resource on one body. Stays in the namespace Kethane, for other mods.
/// </summary>
public interface IBodyResources
{
    ConfigNode Save();
    double MaxQuantity { get; }
    double? GetQuantity(Cell cell);
    double Extract(Cell cell, double amount);
}
