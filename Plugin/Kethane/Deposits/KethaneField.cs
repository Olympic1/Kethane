using System.Collections.Generic;
using GeodesicGrid;
using Kethane.Utilities;

namespace Kethane.Deposits;

/// <summary>
/// One field of a resource: all its cells share the same contents.
/// </summary>
public class KethaneField
{
    // the name of its FieldType in the config
    public string Type { get; internal set; }

    // which of the names in the localization, so that it can be translated
    public int NameIndex { get; internal set; }

    // metres below the surface
    public double Depth { get; internal set; }

    public double Quantity { get; internal set; }
    public double InitialQuantity { get; internal set; }

    // the first one is the middle
    public IList<Cell> Cells { get; internal set; }

    public string Name
    {
        get
        {
            var names = Texts.Get("Field_Names").Split(',');
            var name = names[NameIndex % names.Length].Trim();
            var round = NameIndex / names.Length;
            return round == 0 ? name : name + " " + (round + 1);
        }
    }
}
