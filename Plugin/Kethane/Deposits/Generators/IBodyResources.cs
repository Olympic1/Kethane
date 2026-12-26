using GeodesicGrid;

namespace Kethane.Deposits.Generators;

/// <summary>
/// The deposits of one resource on one body.
/// </summary>
public interface IBodyResources
{
    ConfigNode Save();
    double MaxQuantity { get; }
    double? GetQuantity(Cell cell);
    double Extract(Cell cell, double amount);
}
