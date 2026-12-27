using System.Collections.Generic;
using GeodesicGrid;

namespace Kethane.Deposits.Generators;

/// <summary>
/// For generators that have separate fields, next to IBodyResources.
/// </summary>
public interface IFieldResources
{
    IEnumerable<KethaneField> Fields { get; }

    // null if there is no field in the cell
    KethaneField GetField(Cell cell);

    // the name of the kind of field for the player, null if it has none
    string GetTypeTitle(KethaneField field);
}
