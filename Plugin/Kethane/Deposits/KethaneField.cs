using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Utilities;

namespace Kethane.Deposits;

/// <summary>
/// One field of a resource: all its cells share the same contents.
/// </summary>
public partial class KethaneField
{
    // the name of its FieldType in the config, null for deposits from before there were kinds
    public string Type { get; internal set; }

    // which of the names in the localization, so that it can be translated
    public int NameIndex { get; internal set; }

    // meters below the surface, 0 if unknown
    public double Depth { get; internal set; }

    // what it holds when it is full
    public double InitialQuantity { get; internal set; }

    // for a field with a kind, the first one is the middle
    public IList<Cell> Cells
    {
        get
        {
            if (cells == null && FindCells != null) { FindCells(); }
            return cells ?? (cells = new Cell[0]);
        }
        internal set { cells = value; }
    }

    private IList<Cell> cells;

    // sets the cells when they are first needed, for a generator that takes long to find them
    internal Action FindCells;

    public string Name
    {
        get { return GetName(NameIndex); }
    }

    internal static string GetName(int index)
    {
        var names = Texts.Get("Field_Names").Split(',');
        var name = names[index % names.Length].Trim();
        var round = index / names.Length;
        return round == 0 ? name : name + " " + (round + 1);
    }

    // as many as there are names in the English localization
    private const int nameCount = 48;

    // Every field on a body has its own name.
    internal static List<int> PickNames(int count, System.Random random)
    {
        return Enumerable.Range(0, Math.Max(nameCount, count)).OrderBy(n => n / nameCount).ThenBy(n => random.Next()).Take(count).ToList();
    }
}
