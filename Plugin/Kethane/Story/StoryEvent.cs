namespace Kethane.Story;

/// <summary>
/// What a page of the logbook can wait for. The names are in the configs and in the saved games.
/// </summary>
public enum StoryEvent
{
    // always true
    GameStarted,
    // one of the parts can be used, or is for sale
    PartUnlocked,
    // a field, or another deposit, has been scanned
    FieldFound,
    // the kinds of field that have been scanned on one body, or the fields themselves if they have no kind
    KindsFound,
    // a test drilling has been completed
    FieldTested,
    Drilled,
    // a converter used the resource
    Converted,
    // how much a field has lost, from 0 to 1
    FieldDrained,
    // the whole days on Kerbin since a field was last drilled, if something has grown back
    FieldRested,
    // a field was drilled to death
    FieldDied,
    KerbalBlended,
}
